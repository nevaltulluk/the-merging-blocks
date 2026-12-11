using UnityEngine;
using UnityEngine.UI;

namespace MergingBlocks.Game.Menu
{
    // One offer card in the shop prefab. Its look and text are authored in the prefab; this only says
    // which ShopCatalog package it sells and which button claims it.
    public sealed class ShopOfferCard : MonoBehaviour
    {
        [Tooltip("The ShopCatalog package id, e.g. gold_500. A card whose id the catalog does not know is hidden.")]
        [SerializeField] private string _packageId;
        [SerializeField] private Button _claim;

        public string PackageId => _packageId;
        public Button Claim => _claim;
    }
}
