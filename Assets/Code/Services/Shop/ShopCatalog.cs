using System.Collections.Generic;
using MergingBlocks.Services.Powerups;
using MergingBlocks.Services.Progress;

namespace MergingBlocks.Services.Shop
{
    // One thing the shop sells: some gold, some boosters, or both.
    public sealed class ShopPackage
    {
        public ShopPackage(string id, int gold, int boosters)
        {
            Id = id;
            Gold = gold;
            Boosters = boosters;
        }

        public string Id { get; }
        public int Gold { get; }

        // Split evenly between the powerups, Hint first: 4 is 2 Hints and 2 Fresh Trays.
        public int Boosters { get; }
    }

    // The mock shop: every package is free for now, so boosters and gold can be tried and tested before
    // real payments exist. Swapping in a store later only changes how Buy is reached, not what it gives.
    public static class ShopCatalog
    {
        public static readonly IReadOnlyList<ShopPackage> Packages = new[]
        {
            new ShopPackage("bundle_large", 1000, 4),
            new ShopPackage("bundle_small", 500, 2),
            new ShopPackage("gold_500", 500, 0),
            new ShopPackage("gold_200", 200, 0),
            new ShopPackage("gold_100", 100, 0)
        };

        private static readonly Powerup[] BoosterOrder = { Powerup.Hint, Powerup.FreshTray };

        // Gives the package (gold first, then boosters) and returns how many boosters were actually
        // added: fewer than promised when the player is at the cap for one of them.
        public static int Buy(ShopPackage package, IUserDataStore store)
        {
            store.AddGold(package.Gold);

            int added = 0;
            for (int i = 0; i < package.Boosters; i++)
            {
                added += store.AddPowerup(BoosterOrder[i % BoosterOrder.Length]);
            }

            return added;
        }
    }
}
