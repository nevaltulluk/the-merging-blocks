using System;
using TMPro;
using UnityEngine;

namespace MergingBlocks.Game.UI
{
    // One look for a two-layer text: the material for the clean front letters and the one for the thick
    // outline behind them (its TextBackLayer). Lets code switch a text's look at runtime, for example when the
    // colour of what it sits on changes. Filled in by Window > Merging Blocks > Apply Game Font.
    [Serializable]
    public struct TextStyle
    {
        public Material Front;
        public Material Back;

        public void ApplyTo(TMP_Text text)
        {
            if (Front != null)
            {
                text.fontSharedMaterial = Front;
            }

            TextBackLayer back = TextBackLayer.Find(text);
            if (back != null && Back != null)
            {
                back.GetComponent<TMP_Text>().fontSharedMaterial = Back;
            }
        }
    }
}
