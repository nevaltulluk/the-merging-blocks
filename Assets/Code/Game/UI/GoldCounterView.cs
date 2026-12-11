using TMPro;
using UnityEngine;

namespace MergingBlocks.Game.UI
{
    // The gold badge (Prefabs/UI/GoldCounter): its art and layout live in the prefab; code only sets
    // the amount.
    public sealed class GoldCounterView : MonoBehaviour
    {
        [SerializeField] private TMP_Text _amount;

        public TMP_Text Amount => _amount;

        public void Show(int balance) => GoldCounter.Show(_amount, balance);
    }
}
