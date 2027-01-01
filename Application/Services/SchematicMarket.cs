// File: SchematicMarket.cs
// Purpose: Shared server-wide Schematix market listings and seller earnings.
// Spec: Section 10.4 - Market flow
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;
using System.Linq;
using ElementalSynthesis.Core;

namespace ElementalSynthesis.Application.Services;

/// <summary>
/// Holds every schematic currently listed on the server-wide market. The market
/// is one singleton shared by all players and persists to a single JSON file.
/// Listings are licenses: any number of buyers may purchase the same listing
/// until the seller delists it.
/// </summary>
public sealed class SchematicMarket
{
    private readonly object _syncRoot = new();
    private readonly List<Schematic> _listings = new();
    private readonly Dictionary<string, double> _pendingEarnings = new(StringComparer.Ordinal);
    private readonly string? _filePath;

    /// <summary>
    /// Creates a market, loading any existing file.
    /// </summary>
    /// <param name="filePath">The JSON file used for persistence, or null for memory only.</param>
    public SchematicMarket(string? filePath = null)
    {
        _filePath = string.IsNullOrWhiteSpace(filePath) ? null : filePath;
        if (_filePath is null) return;

        var loaded = SchematicFileStore.Load(_filePath, out var pending);
        foreach (var schematic in loaded)
            _listings.Add(schematic);
        foreach (var entry in pending)
            _pendingEarnings[entry.Key] = entry.Value;
    }

    /// <summary>Raised after a listing or pending seller earnings change.</summary>
    public event EventHandler? Changed;

    /// <summary>A snapshot of every active listing, oldest first.</summary>
    public IReadOnlyList<Schematic> Listings
    {
        get
        {
            lock (_syncRoot) return _listings.ToArray();
        }
    }

    /// <summary>Finds an active listing by identity, or null.</summary>
    public Schematic? Find(string schematicId)
    {
        if (string.IsNullOrWhiteSpace(schematicId)) return null;
        lock (_syncRoot)
        {
            return _listings.FirstOrDefault(schematic =>
                string.Equals(schematic.Id, schematicId.Trim(), StringComparison.Ordinal));
        }
    }

    /// <summary>Gets the listings created by one seller.</summary>
    public IReadOnlyList<Schematic> GetSellerListings(string sellerId)
    {
        if (string.IsNullOrWhiteSpace(sellerId)) return Array.Empty<Schematic>();
        lock (_syncRoot)
        {
            return _listings.Where(schematic =>
                string.Equals(schematic.SellerId, sellerId.Trim(), StringComparison.Ordinal)).ToArray();
        }
    }

    /// <summary>Gets a seller's earnings that have not been credited yet.</summary>
    public double GetPendingEarnings(string sellerId)
    {
        if (string.IsNullOrWhiteSpace(sellerId)) return 0;
        lock (_syncRoot)
        {
            return _pendingEarnings.TryGetValue(sellerId.Trim(), out var amount) ? amount : 0;
        }
    }

    /// <summary>
    /// Adds a schematic to the market and persists it. No component or listing
    /// fee is charged here; the seller only sets the one-time schematic price.
    /// </summary>
    /// <param name="schematic">The schematic to list.</param>
    /// <param name="error">Failure reason, or null on success.</param>
    /// <returns>true when the listing was added.</returns>
    public bool TryList(Schematic schematic, out string? error)
    {
        ArgumentNullException.ThrowIfNull(schematic);
        error = null;

        if (!schematic.IsListed)
        {
            error = "The schematic is not marked as listed.";
            return false;
        }

        lock (_syncRoot)
        {
            if (_listings.Any(existing => string.Equals(existing.Id, schematic.Id, StringComparison.Ordinal)))
            {
                error = "This schematic is already listed.";
                return false;
            }

            if (_listings.Any(existing => string.Equals(
                    existing.Name, schematic.Name, StringComparison.OrdinalIgnoreCase)))
            {
                error = $"A schematic named '{schematic.Name}' is already listed.";
                return false;
            }

            _listings.Add(schematic);
            if (!PersistLocked())
            {
                _listings.Remove(schematic);
                error = "The schematic market could not be written to disk.";
                return false;
            }
        }

        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }

    /// <summary>
    /// Removes one of a seller's listings. The seller keeps the original
    /// arrangement; buyers that already purchased it keep their own copy.
    /// </summary>
    /// <param name="schematicId">Listing identity.</param>
    /// <param name="sellerId">Identity of the seller requesting removal.</param>
    /// <param name="error">Failure reason, or null on success.</param>
    /// <returns>true when the listing was removed.</returns>
    public bool TryDelist(string schematicId, string sellerId, out string? error)
    {
        error = null;
        if (string.IsNullOrWhiteSpace(schematicId) || string.IsNullOrWhiteSpace(sellerId))
        {
            error = "A schematic and seller are required.";
            return false;
        }

        lock (_syncRoot)
        {
            var index = _listings.FindIndex(schematic =>
                string.Equals(schematic.Id, schematicId.Trim(), StringComparison.Ordinal));
            if (index < 0)
            {
                error = "Schematic listing not found.";
                return false;
            }

            var listing = _listings[index];
            if (!string.Equals(listing.SellerId, sellerId.Trim(), StringComparison.Ordinal))
            {
                error = "Only the seller can delist this schematic.";
                return false;
            }

            _listings.RemoveAt(index);
            if (!PersistLocked())
            {
                _listings.Insert(index, listing);
                error = "The schematic market could not be written to disk.";
                return false;
            }
        }

        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }

    /// <summary>
    /// Resolves a listing for a buyer. The listing remains available for other
    /// buyers, so this method does not remove or mutate it.
    /// </summary>
    /// <param name="schematicId">Listing identity.</param>
    /// <param name="buyerId">Identity of the buyer.</param>
    /// <param name="schematic">The listing, or null on failure.</param>
    /// <param name="price">The listing's one-time purchase price.</param>
    /// <param name="error">Failure reason, or null on success.</param>
    /// <returns>true when the buyer may purchase the listing.</returns>
    public bool TryPurchase(
        string schematicId,
        string buyerId,
        out Schematic? schematic,
        out double price,
        out string? error)
    {
        schematic = null;
        price = 0;
        error = null;

        if (string.IsNullOrWhiteSpace(buyerId))
        {
            error = "A signed-in buyer is required.";
            return false;
        }

        lock (_syncRoot)
        {
            schematic = _listings.FirstOrDefault(listing =>
                string.Equals(listing.Id, schematicId?.Trim(), StringComparison.Ordinal));
            if (schematic is null)
            {
                error = "Schematic listing not found.";
                return false;
            }

            if (string.Equals(schematic.SellerId, buyerId.Trim(), StringComparison.Ordinal))
            {
                error = "You cannot buy your own listing.";
                schematic = null;
                return false;
            }

            price = schematic.SchematicPrice;
            return true;
        }
    }

    /// <summary>
    /// Records a completed sale for the seller. Earnings are persisted until a
    /// live session claims them, so an offline seller is still paid.
    /// </summary>
    /// <param name="sellerId">Identity of the seller.</param>
    /// <param name="amount">Sale amount.</param>
    public void RecordSale(string sellerId, double amount)
    {
        if (string.IsNullOrWhiteSpace(sellerId) || !double.IsFinite(amount) || amount <= 0) return;

        lock (_syncRoot)
        {
            _pendingEarnings[sellerId.Trim()] =
                _pendingEarnings.GetValueOrDefault(sellerId.Trim()) + amount;
            PersistLocked();
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Removes and returns a seller's pending earnings. When the market cannot
    /// be persisted the earnings are restored so they are not paid twice.
    /// </summary>
    /// <param name="sellerId">Identity of the seller.</param>
    /// <returns>The amount claimed, or 0 when nothing was pending or writing failed.</returns>
    public double ClaimEarnings(string sellerId)
    {
        if (string.IsNullOrWhiteSpace(sellerId)) return 0;

        lock (_syncRoot)
        {
            if (!_pendingEarnings.TryGetValue(sellerId.Trim(), out var amount) || amount <= 0)
                return 0;

            _pendingEarnings.Remove(sellerId.Trim());
            if (!PersistLocked())
            {
                _pendingEarnings[sellerId.Trim()] = amount;
                return 0;
            }
            return amount;
        }
    }

    private bool PersistLocked()
    {
        if (_filePath is null) return true;
        return SchematicFileStore.Save(_listings, _pendingEarnings, _filePath);
    }
}
