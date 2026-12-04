using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Purchasing;
using UnityTemplate.Core;

namespace UnityTemplate.Ads
{
    /// <summary>The remove-ads pass, a non-consumable in-app purchase through Unity IAP: connects to the store, fetches the product and the player's purchases, and turns ads off for good when the pass is bought or restored. Does nothing while AdsSettings doesn't have the pass on sale.</summary>
    public sealed class AdPassService : IDisposable
    {
        private readonly AdsSettings settings;
        private readonly AdsService ads;
        private StoreController store;
        private Product removeAdsProduct;

        public bool IsActive => settings != null && settings.IsRemoveAdsForSale;
        public bool CanBuy => IsActive && !ads.IsAdFree && removeAdsProduct != null && removeAdsProduct.availableToPurchase;
        public string Price => removeAdsProduct?.metadata.localizedPriceString ?? string.Empty;

        /// <summary>Raised when the product, its price or ownership changes, so the Store row can follow.</summary>
        public event Action Changed;

        /// <summary>Creates the service; nothing connects until Initialise.</summary>
        public AdPassService(AdsSettings settings, AdsService ads)
        {
            this.settings = settings;
            this.ads = ads;
        }

        /// <summary>Subscribes to every store event, then connects; called once from GameInitialiser.Start, and does nothing while the pass isn't on sale.</summary>
        public async void Initialise()
        {
            if (!IsActive)
            {
                return;
            }
            store = UnityIAPServices.StoreController();
            store.OnStoreConnected += OnStoreConnected;
            store.OnStoreDisconnected += OnStoreDisconnected;
            store.OnProductsFetched += OnProductsFetched;
            store.OnProductsFetchFailed += OnProductsFetchFailed;
            store.OnPurchasesFetched += OnPurchasesFetched;
            store.OnPurchasesFetchFailed += OnPurchasesFetchFailed;
            store.OnPurchasePending += OnPurchasePending;
            store.OnPurchaseConfirmed += OnPurchaseConfirmed;
            store.OnPurchaseFailed += OnPurchaseFailed;
            store.OnPurchaseDeferred += OnPurchaseDeferred;
            try
            {
                await store.Connect();
            }
            catch (Exception exception)
            {
                Debug.LogWarning("The store could not connect, so the remove-ads pass is unavailable: " + exception.Message);
            }
        }

        /// <summary>Opens the store's purchase sheet for the pass.</summary>
        public void Buy()
        {
            if (CanBuy)
            {
                store.PurchaseProduct(removeAdsProduct);
            }
        }

        /// <summary>Asks the store to deliver past purchases again (Apple requires a button for this); restored passes arrive as pending orders.</summary>
        public void Restore(Action<bool> onFinished)
        {
            if (store == null)
            {
                onFinished?.Invoke(false);
                return;
            }
            store.RestoreTransactions((isSuccess, error) =>
            {
                if (!isSuccess)
                {
                    Debug.LogWarning("Restoring purchases failed: " + error);
                }
                onFinished?.Invoke(isSuccess);
            });
        }

        /// <summary>Stops listening to the store.</summary>
        public void Dispose()
        {
            if (store == null)
            {
                return;
            }
            store.OnStoreConnected -= OnStoreConnected;
            store.OnStoreDisconnected -= OnStoreDisconnected;
            store.OnProductsFetched -= OnProductsFetched;
            store.OnProductsFetchFailed -= OnProductsFetchFailed;
            store.OnPurchasesFetched -= OnPurchasesFetched;
            store.OnPurchasesFetchFailed -= OnPurchasesFetchFailed;
            store.OnPurchasePending -= OnPurchasePending;
            store.OnPurchaseConfirmed -= OnPurchaseConfirmed;
            store.OnPurchaseFailed -= OnPurchaseFailed;
            store.OnPurchaseDeferred -= OnPurchaseDeferred;
        }

        /// <summary>Fetches the pass once the store is connected.</summary>
        private void OnStoreConnected()
        {
            store.FetchProducts(new List<ProductDefinition> { new(settings.RemoveAdsProductId, ProductType.NonConsumable) });
        }

        /// <summary>Logs a lost store connection; the pass stays unavailable until it reconnects.</summary>
        private void OnStoreDisconnected(StoreConnectionFailureDescription failure)
        {
            Debug.LogWarning("The store disconnected: " + failure.Message);
            Changed?.Invoke();
        }

        /// <summary>Keeps the pass's product (for its price) and checks whether the player already owns it.</summary>
        private void OnProductsFetched(List<Product> products)
        {
            removeAdsProduct = products.Find(product => product.definition.id == settings.RemoveAdsProductId);
            store.FetchPurchases();
            Changed?.Invoke();
        }

        /// <summary>Logs a failed product fetch, e.g. a product id missing from the store.</summary>
        private void OnProductsFetchFailed(ProductFetchFailed failure)
        {
            Debug.LogWarning("The remove-ads product could not be fetched: " + failure.FailureReason);
        }

        /// <summary>Turns ads off if a confirmed purchase of the pass is found (a reinstall or a new device).</summary>
        private void OnPurchasesFetched(Orders orders)
        {
            foreach (var order in orders.ConfirmedOrders)
            {
                if (ContainsPass(order))
                {
                    ads.SetAdFree(true);
                }
            }
            Changed?.Invoke();
        }

        /// <summary>Logs a failed purchases fetch.</summary>
        private void OnPurchasesFetchFailed(PurchasesFetchFailureDescription failure)
        {
            Debug.LogWarning("Purchases could not be fetched: " + failure.Message);
        }

        /// <summary>Grants the pass (ads off, saved) and then confirms the order, as Unity IAP requires; repeat deliveries just confirm again.</summary>
        private void OnPurchasePending(PendingOrder order)
        {
            if (ContainsPass(order))
            {
                ads.SetAdFree(true);
            }
            store.ConfirmPurchase(order);
            Changed?.Invoke();
        }

        /// <summary>Logs a confirmation that failed; the store delivers the order again next launch.</summary>
        private void OnPurchaseConfirmed(Order order)
        {
            if (order is FailedOrder failed)
            {
                Debug.LogWarning("Confirming the purchase failed: " + failed.FailureReason + " " + failed.Details);
            }
        }

        /// <summary>Logs a cancelled or failed purchase.</summary>
        private void OnPurchaseFailed(FailedOrder order)
        {
            GameLog.Info("The purchase did not complete: " + order.FailureReason + " " + order.Details);
            Changed?.Invoke();
        }

        /// <summary>Waits for approval (Ask to Buy, Google Play pending payments); the pass is granted when the order turns pending.</summary>
        private void OnPurchaseDeferred(DeferredOrder order)
        {
            GameLog.Info("The purchase is waiting for approval.");
        }

        /// <summary>True when an order contains the remove-ads pass.</summary>
        private bool ContainsPass(Order order)
        {
            foreach (var item in order.CartOrdered.Items())
            {
                if (item.Product.definition.id == settings.RemoveAdsProductId)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
