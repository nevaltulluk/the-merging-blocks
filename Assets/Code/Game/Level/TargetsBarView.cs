using UnityEngine;

namespace MergingBlocks.Game.Level
{
    // The row of target chips at the top of a level (Prefabs/UI/TargetsBar). Its layout group lines
    // the chips up; each chip is a copy of the inactive template inside the prefab.
    public sealed class TargetsBarView : MonoBehaviour
    {
        [SerializeField] private TargetChipView _chipTemplate;

        public TargetChipView AddChip(string name)
        {
            TargetChipView chip = Instantiate(_chipTemplate, _chipTemplate.transform.parent, false);
            chip.name = name;
            chip.gameObject.SetActive(true);
            return chip;
        }
    }
}
