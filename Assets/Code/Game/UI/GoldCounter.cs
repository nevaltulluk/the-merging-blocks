using System.Globalization;
using TMPro;

namespace MergingBlocks.Game.UI
{
    // How a gold balance is written, shared by the menu's counter (GoldCounterView) and the shop's.
    public static class GoldCounter
    {
        public static void Show(TMP_Text amount, int balance)
        {
            amount.text = balance.ToString("N0", CultureInfo.InvariantCulture);
        }
    }
}
