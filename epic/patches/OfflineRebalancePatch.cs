using System;
using System.Collections.Generic;
using System.Linq;
using ABH.Shared.BalancingData;
using ABH.Shared.Generic;
using ABH.Shared.Models.Generic;
using Chimera.Library.Components.Interfaces;

public static class OfflineRebalancePatch
{
	private static IBalancingDataLoaderService s_appliedService;

	public static void Apply(IBalancingDataLoaderService service)
	{
		if (service == null || ReferenceEquals(s_appliedService, service))
		{
			return;
		}
		s_appliedService = service;

		DebugLog.Log("[OfflineRebalancePatch] Applying v1.1 two-currency offline rebalance...");

		PatchGameConstants(service);
		PatchSocialEnvironment(service);
		PatchBuyableShopOffers(service);
		PatchGachaOffers(service);
		PatchGachaLootTables(service);
		PatchChronicleCaves(service);
		PatchHotspots(service);
		PatchExperienceCurvesAndLevelRewards(service);
		PatchEnchanting(service);
		PatchGoldenPigAndPigs(service);
		PatchRewardLootTables(service);

		DebugLog.Log("[OfflineRebalancePatch] v1.1 rebalance applied successfully.");
	}

	private static void PatchGameConstants(IBalancingDataLoaderService service)
	{
		var list = service.GetBalancingDataList<GameConstantsBalancingData>() as List<GameConstantsBalancingData>;
		if (list == null) return;

		foreach (var gc in list)
		{
			switch (gc.NameId)
			{
				// Restore Daily Golden Pig (was 10 years in 3.0.1 sunset) -> every 2 hours
				case "TimeGoldenPigSpawn":
					gc.FloatValue = 7200f;
					break;
				case "TimeGoldenPigMoveOn":
					gc.FloatValue = 3600f;
					break;
				// Map resource nodes: 2h respawn (was 20h), 15 per node (was 10)
				case "TimeForResourceRespawn":
					gc.FloatValue = 7200f;
					break;
				case "ResourceSpawnAmountPerNode":
					gc.FloatValue = 15f;
					break;
				// Dojo refresh: 30 min (was 3h)
				case "TimeForNextClassUpgrade":
					gc.FloatValue = 1800f;
					break;
				// Free Gacha every 6h (was 24h), Video Gacha every 4h (240 min, was 720 min)
				case "FreeGachaTimespan":
					gc.FloatValue = 21600f;
					break;
				case "GachaVideoTimespan":
					gc.FloatValue = 240f;
					break;
				case "EventPointBoostVideoTimeSpan":
				case "ArenaPointBoostVideoTimeSpan":
				case "CinemaNodeVideoTimeSpan":
					gc.FloatValue = 1800f;
					break;
				// Rainbow Bar: 10 points per roll -> guaranteed Set Item every 10 rolls (was 50 rolls)
				case "GachaUsesFromNormalOffer":
				case "GachaUsesFromHighOffer":
				case "PvpGachaUsesFromNormalOffer":
				case "PvpGachaUsesFromHighOffer":
					gc.FloatValue = 10f;
					break;
				// Fair Lucky Coin costs for convenience / emergency actions
				case "MightyEagleBirdReqirement":
					SetPay(gc.RequirementValue, "lucky_coin", 5f); // was 15 LC
					break;
				case "ReviveBirdsRequirement":
				case "ReviveBirdsPvpRequirement":
					SetPay(gc.RequirementValue, "lucky_coin", 4f); // was 10-15 LC
					break;
				case "ReviveSingleBirdsRequirement":
					SetPay(gc.RequirementValue, "lucky_coin", 2f); // was 5 LC
					break;
				case "NextClassSkipRequirement":
					SetPay(gc.RequirementValue, "lucky_coin", 2f); // was 5 LC
					break;
				case "DungeonSkipRequirement":
					SetPay(gc.RequirementValue, "lucky_coin", 3f); // was 15 LC
					break;
				case "RerollChestRequirement":
					SetPay(gc.RequirementValue, "lucky_coin", 2f); // was 10 LC
					break;
				case "RerollChestCostMax":
					gc.FloatValue = 15f; // was 320 LC
					break;
				case "RerollChestCostIncrease":
					gc.FloatlistValue = new List<float> { 2f, 4f, 8f, 15f };
					break;
			}
		}
	}

	private static void PatchSocialEnvironment(IBalancingDataLoaderService service)
	{
		var list = service.GetBalancingDataList<SocialEnvironmentBalancingData>() as List<SocialEnvironmentBalancingData>;
		if (list == null) return;

		foreach (var s in list)
		{
			s.TimeForGetFriendBird = 1800u; // 30 min (was 12h)
			s.TimeForFreeGachaRollSpawn = 21600u; // 6h (was 24h)
			s.FriendshipGateHelpCooldown = 0u;
			s.FriendshipEssenceCooldown = 0u;
			s.McCoolVisitMinCooldown = 14400; // 4h (was 4 days)
			s.McCoolVisitMaxCooldown = 28800; // 8h (was 7 days)
			SetPay(s.MightyEagleBirdReqirement, "lucky_coin", 5f);
			SetPay(s.SkipCooldownRequirement, "lucky_coin", 2f);
		}
	}

	private static void PatchBuyableShopOffers(IBalancingDataLoaderService service)
	{
		var list = service.GetBalancingDataList<BuyableShopOfferBalancingData>() as List<BuyableShopOfferBalancingData>;
		if (list == null) return;

		foreach (var offer in list)
		{
			var cat = offer.Category ?? string.Empty;
			var id = offer.NameId ?? string.Empty;

			// Unlock all 20 hidden Elite upgrades so every class can reach Elite offline
			if (cat == "shop_global_classes" && offer.HideUnlessOnSale)
			{
				offer.HideUnlessOnSale = false;
			}

			// Friendship Gate bypass: 2 LC per friend (10 LC per gate, was 25 LC)
			if (cat == "friend_gate" && id == "offer_buy_friend_for_gate")
			{
				ReplacePayCurrency(offer.BuyRequirements, "lucky_coin", "lucky_coin", 2f);
				continue;
			}

			// Mighty Eagle's Dojo: 2x Mastery XP (1000 XP single/bird, 2500 XP all)
			// Single class & bird offers use Snoutlings; All-Birds offer stays Lucky Coins (12 LC)
			if (cat == "shop_dojo_mastery")
			{
				if (offer.OfferContents != null)
				{
					var keys = offer.OfferContents.Keys.ToList();
					foreach (var k in keys)
					{
						var mult = id == "offer_mastery_all" ? 2.5f : 2f;
						offer.OfferContents[k] = (int)Math.Round(offer.OfferContents[k] * mult);
					}
				}
				if (id == "offer_mastery_all")
				{
					ReplacePayCurrency(offer.BuyRequirements, "lucky_coin", "lucky_coin", 12f); // was 75 LC
				}
				else if (id.StartsWith("offer_mastery_bird_"))
				{
					ReplacePayCurrency(offer.BuyRequirements, "lucky_coin", "gold", 250f); // was 15 LC
				}
				continue;
			}

			// Premium Classes & Elite Skins: KEEP in Lucky Coins at fair, earnable prices!
			if (cat == "shop_global_classes" || cat.StartsWith("shop_trainer_"))
			{
				if (id.Contains("skin"))
				{
					// All 30 Elite skins: 25 LC (was 90 LC)
					ReplacePayCurrency(offer.BuyRequirements, "lucky_coin", "lucky_coin", 25f);
				}
				else
				{
					var lc = GetPayValue(offer.BuyRequirements, "lucky_coin");
					if (lc > 0f)
					{
						// 130 LC classes -> 40 LC; 260 LC classes -> 65 LC
						var newLc = lc <= 150f ? 40f : 65f;
						ReplacePayCurrency(offer.BuyRequirements, "lucky_coin", "lucky_coin", newLc);
					}
				}
				continue;
			}

			// Camp permanent upgrades & Shards bundles: KEEP in Lucky Coins at fair prices!
			if (cat == "shop_global_specials")
			{
				if (id == "offer_permanent_golden_chili_standard")
					ReplacePayCurrency(offer.BuyRequirements, "lucky_coin", "lucky_coin", 45f); // was 125 LC
				else if (id == "offer_permanent_forge_standard_01" || id == "offer_upgrade_cauldron_permanent_01")
					ReplacePayCurrency(offer.BuyRequirements, "lucky_coin", "lucky_coin", 40f); // was 125 LC
				else if (id == "offer_permanent_forge_standard_02" || id == "offer_upgrade_cauldron_permanent_02")
					ReplacePayCurrency(offer.BuyRequirements, "lucky_coin", "lucky_coin", 120f); // was 700 LC
				else if (id == "offer_shards_bundle_01")
				{
					ReplacePayCurrency(offer.BuyRequirements, "lucky_coin", "lucky_coin", 5f); // was 15 LC
					if (offer.OfferContents != null && offer.OfferContents.ContainsKey("shard"))
						offer.OfferContents["shard"] = 10; // 10 shards for 5 LC
				}
				else if (id == "offer_shards_bundle_02")
					ReplacePayCurrency(offer.BuyRequirements, "lucky_coin", "lucky_coin", 20f); // 50 shards for 20 LC (was 125 LC)
				else if (id == "offer_resource_bundle_01" || id == "offer_ingredient_bundle_01")
					ReplacePayCurrency(offer.BuyRequirements, "lucky_coin", "lucky_coin", 10f); // was 40 LC
				continue;
			}

			// Soft currency & Friendship Essence exchange
			if (cat == "shop_global_premium_soft")
			{
				if (id == "offer_friendship_essence_few")
					ReplacePayCurrency(offer.BuyRequirements, "lucky_coin", "lucky_coin", 5f); // 10 essence for 5 LC (was 40 LC)
				else if (id == "offer_friendship_essence_medium")
					ReplacePayCurrency(offer.BuyRequirements, "lucky_coin", "lucky_coin", 15f); // 40 essence for 15 LC (was 100 LC)
				else if (id == "offer_coins_few")
					ReplacePayCurrency(offer.BuyRequirements, "lucky_coin", "lucky_coin", 5f); // 250 gold for 5 LC (was 20 LC)
				else if (id == "offer_coins_medium")
					ReplacePayCurrency(offer.BuyRequirements, "lucky_coin", "lucky_coin", 40f); // 3000 gold for 40 LC (was 200 LC)
				else if (id == "offer_coins_lots")
					ReplacePayCurrency(offer.BuyRequirements, "lucky_coin", "lucky_coin", 180f); // 17500 gold for 180 LC (was 1000 LC)
				continue;
			}

			// Instant Friendship Essence: 1 LC (was 5 LC)
			if (id == "offer_instant_resource_friendship_essence")
			{
				ReplacePayCurrency(offer.BuyRequirements, "lucky_coin", "lucky_coin", 1f);
			}
			else if (cat == "global_shop_01_potions")
			{
				if (id == "offer_world_potion_purify")
					ReplacePayCurrency(offer.BuyRequirements, "lucky_coin", "lucky_coin", 4f); // was 15 LC
				else if (id == "offer_world_potion_xp_02")
					ReplacePayCurrency(offer.BuyRequirements, "lucky_coin", "lucky_coin", 10f); // was 45 LC
				else if (id == "offer_world_potion_damage_all_02")
					ReplacePayCurrency(offer.BuyRequirements, "lucky_coin", "lucky_coin", 10f); // was 45 LC
			}
		}
	}

	private static void PatchGachaOffers(IBalancingDataLoaderService service)
	{
		var list = service.GetBalancingDataList<GachaShopOfferBalancingData>() as List<GachaShopOfferBalancingData>;
		if (list == null) return;

		foreach (var g in list)
		{
			var lc = GetPayValue(g.BuyRequirements, "lucky_coin");
			if (lc <= 0f) continue;

			// Keep Gacha in Lucky Coins, tuned to offline LC income:
			// Single roll: 2 LC (was 3-5 LC) | 10x roll: 15 LC (was 27-45 LC) | Preview: 30 LC (was 100 LC)
			if (lc <= 5f)
				ReplacePayCurrency(g.BuyRequirements, "lucky_coin", "lucky_coin", 2f);
			else if (lc <= 50f)
				ReplacePayCurrency(g.BuyRequirements, "lucky_coin", "lucky_coin", 15f);
			else
				ReplacePayCurrency(g.BuyRequirements, "lucky_coin", "lucky_coin", 30f);
		}
	}

	private static void PatchGachaLootTables(IBalancingDataLoaderService service)
	{
		var list = service.GetBalancingDataList<LootTableBalancingData>() as List<LootTableBalancingData>;
		if (list == null) return;

		foreach (var lt in list)
		{
			if (lt.LootTableEntries == null || !lt.NameId.Contains("gacha") || !lt.NameId.Contains("first_step"))
				continue;

			var setEntry = lt.LootTableEntries.FirstOrDefault(e => e.NameId.Contains("_set_content"));
			if (setEntry == null || setEntry.Probability >= 12f)
				continue;

			// 12% Set Item chance normally (was 2-3%), 25% during Rainbow Riot
			var targetSetProb = lt.NameId.Contains("riot") ? 25f : 12f;
			var delta = targetSetProb - setEntry.Probability;
			setEntry.Probability = targetSetProb;

			var lowEntry = lt.LootTableEntries.FirstOrDefault(e => e.CurrentPlayerLevelDelta == -1 && e.Probability > delta);
			if (lowEntry != null)
			{
				lowEntry.Probability -= delta;
			}
			else
			{
				var midEntry = lt.LootTableEntries.FirstOrDefault(e => e.CurrentPlayerLevelDelta == 0 && e.Probability > delta);
				if (midEntry != null)
					midEntry.Probability -= delta;
			}
		}
	}

	private static void PatchChronicleCaves(IBalancingDataLoaderService service)
	{
		var list = service.GetBalancingDataList<ChronicleCaveBattleBalancingData>() as List<ChronicleCaveBattleBalancingData>;
		if (list == null) return;

		foreach (var b in list)
		{
			if (b.MaxBirdsInBattle == 3 && b.UsableFriendBirdsCount == 1)
			{
				b.UsableFriendBirdsCount = 0; // 3 own birds instead of 2 + friend
			}
		}
	}

	private static void PatchHotspots(IBalancingDataLoaderService service)
	{
		var list = service.GetBalancingDataList<HotspotBalancingData>() as List<HotspotBalancingData>;
		if (list == null) return;

		foreach (var h in list)
		{
			// Keep IsSpecificWeekday in EnterRequirements (CampStateMgr.SetupDungeonInfos depends on it);
			// weekday unlock is handled in RequirementOperationServiceRealImpl.
			// Give Daily Dungeons a fair 30 min cooldown (instead of 24h or 0s infinite spam).
			if (h.CooldownInSeconds > 0 && h.NameId != null && h.NameId.Contains("dungeon"))
			{
				h.CooldownInSeconds = 1800; // 30 min
			}
		}
	}

	private static void PatchExperienceCurvesAndLevelRewards(IBalancingDataLoaderService service)
	{
		var levels = service.GetBalancingDataList<ExperienceLevelBalancingData>() as List<ExperienceLevelBalancingData>;
		if (levels != null)
		{
			foreach (var lv in levels)
			{
				// 20% faster leveling (was 35%) so campaign stays challenging while late Caves don't stall
				if (lv.Experience > 0)
					lv.Experience = Math.Max(25, (int)Math.Round(lv.Experience * 0.80f));

				// Increase level-up Lucky Coin reward from 3 LC to 5 LC (495 LC total from Lv 1..100)
				if (lv.LootTableAdditional != null && lv.LootTableAdditional.ContainsKey("lucky_coin"))
				{
					lv.LootTableAdditional["lucky_coin"] = 5;
				}
			}
		}

		var mastery = service.GetBalancingDataList<ExperienceMasteryBalancingData>() as List<ExperienceMasteryBalancingData>;
		if (mastery != null)
		{
			foreach (var m in mastery)
			{
				// 60% less Mastery XP grind (0.40x instead of 0.25x): ~183k total per class instead of 459k
				if (m.Experience > 0)
					m.Experience = Math.Max(10, (int)Math.Round(m.Experience * 0.40f));
			}
		}
	}

	private static void PatchEnchanting(IBalancingDataLoaderService service)
	{
		var list = service.GetBalancingDataList<EnchantingBalancingData>() as List<EnchantingBalancingData>;
		if (list == null) return;

		foreach (var e in list)
		{
			ScaleEnchantCosts(e.BuyRequirements, 0.65f);
			ScaleEnchantCosts(e.BuyRequirementsSet, 0.65f);
			if (e.SkipCostRequirement != null)
			{
				foreach (var sk in e.SkipCostRequirement)
				{
					if (sk.RequirementType == RequirementType.PayItem && sk.NameId == "lucky_coin")
					{
						sk.Value = Math.Max(2f, (float)Math.Ceiling(sk.Value * 0.25f)); // 2..25 LC instead of 5..100 LC
					}
				}
			}
		}
	}

	private static void ScaleEnchantCosts(List<Requirement> reqs, float factor)
	{
		if (reqs == null) return;
		foreach (var r in reqs)
		{
			if (r.RequirementType == RequirementType.PayItem && (r.NameId == "gold" || r.NameId == "shard"))
			{
				r.Value = Math.Max(1f, (float)Math.Ceiling(r.Value * factor));
			}
		}
	}

	private static void PatchGoldenPigAndPigs(IBalancingDataLoaderService service)
	{
		var pigs = service.GetBalancingDataList<PigBalancingData>() as List<PigBalancingData>;
		if (pigs == null) return;

		foreach (var p in pigs)
		{
			if (p.NameId == "pig_golden_pig" && p.LootTableDefeatBonus != null && p.LootTableDefeatBonus.ContainsKey("lucky_coin"))
			{
				// Daily Golden Pig grants 8 LC (was 1 LC) every 2h
				p.LootTableDefeatBonus["lucky_coin"] = 8;
			}
		}
	}

	private static void PatchRewardLootTables(IBalancingDataLoaderService service)
	{
		var list = service.GetBalancingDataList<LootTableBalancingData>() as List<LootTableBalancingData>;
		if (list == null) return;

		foreach (var lt in list)
		{
			if (lt.LootTableEntries == null) continue;
			var id = lt.NameId ?? string.Empty;

			// Leave individual pig defeat gold at VANILLA values (so normal enemies don't explode into 350 coins!)
			// Only gently boost chests and dungeon/battle wheels by 1.25x, and boost world/cave LC chests by 1.5x.
			var isPigKillGold = id.Contains("_defeated_gold");
			var isChest = id.StartsWith("treasure_chest_") || id.StartsWith("loot_treasurechest_") || id.StartsWith("loot_chronicle_chest_");

			foreach (var entry in lt.LootTableEntries)
			{
				if (entry.BaseValue <= 0) continue;

				if (entry.NameId == "gold" && !id.Contains("shop") && !isPigKillGold)
				{
					entry.BaseValue = Math.Max(1, (int)Math.Round(entry.BaseValue * 1.25f));
				}
				else if (entry.NameId == "lucky_coin" && isChest)
				{
					entry.BaseValue = Math.Max(entry.BaseValue + 2, (int)Math.Round(entry.BaseValue * 1.5f));
				}
				else if (entry.NameId == "lucky_coin" && id == "loot_goldenpig_boss")
				{
					entry.BaseValue = 15; // was 10 LC
				}
			}

			// Chronicle Cave Boss Chests (23 chests: loot_treasurechest_cc_floor_01_boss .. 23_boss):
			// Grant guaranteed 10 Lucky Coins + 5 Shards + 3 Friendship Essence per Cave Boss!
			if (id.StartsWith("loot_treasurechest_cc_floor_") && id.EndsWith("_boss"))
			{
				AddOrUpdateLootEntry(lt.LootTableEntries, "lucky_coin", 1f, 10, 0);
				AddOrUpdateLootEntry(lt.LootTableEntries, "shard", 1f, 5, 0);
				AddOrUpdateLootEntry(lt.LootTableEntries, "friendship_essence", 1f, 3, 0);
			}

			// Daily Dungeon Wheels (20 tables: battle_dungeon_levels_00..09 & battle_dungeon_hard_levels_00..09):
			// Replace 3 of the repetitive gold slices with Lucky Coins, Shards, and Friendship Essence!
			// (Wheel tables MUST stay at 8 entries for the 8-slice prize wheel UI!)
			if (id.StartsWith("battle_dungeon_") && lt.LootTableEntries.Count == 8)
			{
				var isHard = id.Contains("_hard_");
				// Slot 3 -> Lucky Coins (4 normal / 7 hard)
				lt.LootTableEntries[3].NameId = "lucky_coin";
				lt.LootTableEntries[3].BaseValue = isHard ? 7 : 4;
				lt.LootTableEntries[3].Span = 0;

				// Slot 5 -> Enchantment Shards (3 normal / 5 hard)
				lt.LootTableEntries[5].NameId = "shard";
				lt.LootTableEntries[5].BaseValue = isHard ? 5 : 3;
				lt.LootTableEntries[5].Span = 0;

				// Slot 7 -> Friendship Essence (2 normal / 4 hard)
				lt.LootTableEntries[7].NameId = "friendship_essence";
				lt.LootTableEntries[7].BaseValue = isHard ? 4 : 2;
				lt.LootTableEntries[7].Span = 0;
			}
		}
	}

	private static void AddOrUpdateLootEntry(List<LootTableEntry> entries, string nameId, float prob, int baseVal, int span)
	{
		var existing = entries.FirstOrDefault(e => e.NameId == nameId);
		if (existing != null)
		{
			existing.BaseValue = Math.Max(existing.BaseValue, baseVal);
			existing.Probability = prob;
			existing.Span = span;
			return;
		}
		entries.Add(new LootTableEntry
		{
			NameId = nameId,
			Probability = prob,
			BaseValue = baseVal,
			Span = span
		});
	}

	private static void SetPay(Requirement req, string currencyId, float amount)
	{
		if (req == null) return;
		req.RequirementType = RequirementType.PayItem;
		req.NameId = currencyId;
		req.Value = amount;
	}

	private static float GetPayValue(List<Requirement> reqs, string itemNameId)
	{
		if (reqs == null) return 0f;
		var req = reqs.FirstOrDefault(r => r.RequirementType == RequirementType.PayItem && r.NameId == itemNameId);
		return req != null ? req.Value : 0f;
	}

	private static void ReplacePayCurrency(List<Requirement> reqs, string oldNameId, string newNameId, float newValue)
	{
		if (reqs == null) return;
		foreach (var r in reqs)
		{
			if (r.RequirementType == RequirementType.PayItem && r.NameId == oldNameId)
			{
				r.NameId = newNameId;
				r.Value = newValue;
			}
		}
	}
}
