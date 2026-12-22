using HarmonyLib;

namespace GKQuestHelper
{
    /// <summary>
    /// "Put beer on the pallets" only listens for the pallet you build yourself. A game update replaced the one that comes with the
    /// tavern by a different object, and crates never counted at all, so doing what Yorick asks could go unnoticed.
    /// </summary>
    static class PalletFix
    {
        const string Key = "put_beer_into_taverns_rack";

        static bool IsPallet(string id) => id == "tavern_cellar_rack" || id == "tavern_cellar_rack_2";

        [HarmonyPatch(typeof(Inventory), nameof(Inventory.IsTavernPalette))]
        static class LooseMugs
        {
            static void Postfix(string ____obj_id, ref bool __result) { if (!__result) __result = IsPallet(____obj_id); }
        }

        [HarmonyPatch(typeof(WorldGameObject), nameof(WorldGameObject.AddToInventory), typeof(Item))]
        static class Crates
        {
            static void Postfix(WorldGameObject __instance, Item item, bool __result)
            {
                if (!__result || item?.id == null || !item.id.StartsWith("box_beer") || !IsPallet(__instance.obj_id)) return;
                MainGame.me.save.quests.CheckKeyQuests(Key);
            }
        }
    }
}
