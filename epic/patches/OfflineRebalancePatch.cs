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

		DebugLog.Log("[OfflineRebalancePatch] Applying offline P2W removal & progression rebalance...");

		PatchGameConstants(service);
		PatchSocialEnvironment(service);
		PatchBuyableShopOffers(service);
		PatchGachaOffers(service);
		PatchGachaLootTables(service);
		PatchChronicleCaves(service);
		PatchHotspots(service);
		PatchExperienceCurves(service);
		PatchEnchanting(service);
		PatchRewardLootTables(service);

		DebugLog.Log("[OfflineRebalancePatch] Rebalance applied successfully.");
	}

	private static void PatchGameConstants(IBalancingDataLoaderService service)
	{
		var list = service.GetBalancingDataList<GameConstantsBalancingData>() as List<GameConstantsBalancingData>;
		if (list == null) return;

		foreach (var gc in list)
		{
			switch (gc.NameId)
			{
				case "TimeGoldenPigSpawn":
					gc.FloatValue = 1800f; // 30 min instead of 10 years
					break;
				case "TimeGoldenPigMoveOn":
					gc.FloatValue = 1800f;
					break;
				case "TimeForResourceRespawn":
					gc.FloatValue = 1800f; // 30 min instead of 20h
					break;
				case "ResourceSpawnAmountPerNode":
					gc.FloatValue = 25f; // 25 instead of 10
					break;
				case "TimeForNextClassUpgrade":
					gc.FloatValue = 300f; // 5 min Dojo refresh instead of 3h
					break;
				case "FreeGachaTimespan":
					gc.FloatValue = 3600f; // 1h instead of 24h
					break;
				case "GachaVideoTimespan":
					gc.FloatValue = 15f; // 15 min instead of 720 min
					break;
				case "EventPointBoostVideoTimeSpan":
				case "ArenaPointBoostVideoTimeSpan":
				case "CinemaNodeVideoTimeSpan":
					gc.FloatValue = 60f;
					break;
				case "GachaUsesFromNormalOffer":
				case "GachaUsesFromHighOffer":
				case "PvpGachaUsesFromNormalOffer":
				case "PvpGachaUsesFromHighOffer":
					gc.FloatValue = 10f; // 10 rolls = 100 rainbow bar (guaranteed set)
					break;
				case "MightyEagleBirdReqirement":
					SetPayGold(gc.RequirementValue, 100f);
					break;
				case "ReviveBirdsRequirement":
				case "ReviveBirdsPvpRequirement":
					SetPayGold(gc.RequirementValue, 150f);
					break;
				case "ReviveSingleBirdsRequirement":
					SetPayGold(gc.RequirementValue, 75f);
					break;
				case "NextClassSkipRequirement":
					SetPayGold(gc.RequirementValue, 50f);
					break;
				case "DungeonSkipRequirement":
					SetPayGold(gc.RequirementValue, 100f);
					break;
				case "RerollChestRequirement":
					SetPayGold(gc.RequirementValue, 50f);
					break;
				case "RerollChestCostMax":
					gc.FloatValue = 200f;
					break;
				case "RerollChestCostIncrease":
					gc.FloatlistValue = new List<float> { 50f, 100f, 150f, 200f };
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
			s.TimeForGetFriendBird = 60u;
			s.TimeForFreeGachaRollSpawn = 3600u;
			s.FriendshipGateHelpCooldown = 0u;
			s.FriendshipEssenceCooldown = 0u;
			s.McCoolVisitMinCooldown = 1800;
			s.McCoolVisitMaxCooldown = 3600;
			SetPayGold(s.MightyEagleBirdReqirement, 100f);
			SetPayGold(s.SkipCooldownRequirement, 50f);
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

			// Unlock all 20 hidden elite upgrades
			if (cat == "shop_global_classes" && offer.HideUnlessOnSale)
			{
				offer.HideUnlessOnSale = false;
			}

			// Friend gate bypass cost: 5 LC -> 50 Gold per friend (250 Gold per gate)
			if (cat == "friend_gate" && id == "offer_buy_friend_for_gate")
			{
				ReplacePayCurrency(offer.BuyRequirements, "lucky_coin", "gold", 50f);
				continue;
			}

			// Dojo mastery offers: 3x XP and all for Gold
			if (cat == "shop_dojo_mastery")
			{
				if (offer.OfferContents != null)
				{
					var keys = offer.OfferContents.Keys.ToList();
					foreach (var k in keys)
					{
						offer.OfferContents[k] = offer.OfferContents[k] * 3;
					}
				}
				if (id == "offer_mastery_all")
				{
					ReplacePayCurrency(offer.BuyRequirements, "lucky_coin", "gold", 800f);
				}
				else if (id.StartsWith("offer_mastery_bird_"))
				{
					ReplacePayCurrency(offer.BuyRequirements, "lucky_coin", "gold", 250f);
				}
				continue;
			}

			// Global classes & Elite skins: LC -> fair Gold prices
			if (cat == "shop_global_classes" || cat.StartsWith("shop_trainer_"))
			{
				if (id.Contains("skin"))
				{
					ReplacePayCurrency(offer.BuyRequirements, "lucky_coin", "gold", 1500f);
				}
				else
				{
					var lc = GetPayValue(offer.BuyRequirements, "lucky_coin");
					if (lc > 0f)
					{
						var goldCost = lc <= 150f ? 1200f : 2000f;
						ReplacePayCurrency(offer.BuyRequirements, "lucky_coin", "gold", goldCost);
					}
				}
				continue;
			}

			// Camp upgrades, Golden Chili, Shards & Resource bundles
			if (cat == "shop_global_specials")
			{
				if (id == "offer_permanent_golden_chili_standard")
					ReplacePayCurrency(offer.BuyRequirements, "lucky_coin", "gold", 1500f);
				else if (id == "offer_permanent_forge_standard_01" || id == "offer_upgrade_cauldron_permanent_01")
					ReplacePayCurrency(offer.BuyRequirements, "lucky_coin", "gold", 1200f);
				else if (id == "offer_permanent_forge_standard_02" || id == "offer_upgrade_cauldron_permanent_02")
					ReplacePayCurrency(offer.BuyRequirements, "lucky_coin", "gold", 3500f);
				else if (id == "offer_shards_bundle_01")
				{
					ReplacePayCurrency(offer.BuyRequirements, "lucky_coin", "gold", 250f);
					if (offer.OfferContents != null && offer.OfferContents.ContainsKey("shard"))
						offer.OfferContents["shard"] = 10;
				}
				else if (id == "offer_shards_bundle_02")
					ReplacePayCurrency(offer.BuyRequirements, "lucky_coin", "gold", 1000f);
				else if (id == "offer_resource_bundle_01" || id == "offer_ingredient_bundle_01")
					ReplacePayCurrency(offer.BuyRequirements, "lucky_coin", "gold", 400f);
				continue;
			}

			// Friendship essence packs
			if (cat == "shop_global_premium_soft")
			{
				if (id == "offer_friendship_essence_few")
					ReplacePayCurrency(offer.BuyRequirements, "lucky_coin", "gold", 200f);
				else if (id == "offer_friendship_essence_medium")
					ReplacePayCurrency(offer.BuyRequirements, "lucky_coin", "gold", 600f);
				continue;
			}

			// Instant friendship essence & premium potions
			if (id == "offer_instant_resource_friendship_essence")
			{
				ReplacePayCurrency(offer.BuyRequirements, "lucky_coin", "gold", 25f);
			}
			else if (cat == "global_shop_01_potions")
			{
				if (id == "offer_world_potion_purify")
					ReplacePayCurrency(offer.BuyRequirements, "lucky_coin", "gold", 200f);
				else if (id == "offer_world_potion_xp_02")
					ReplacePayCurrency(offer.BuyRequirements, "lucky_coin", "gold", 300f);
				else if (id == "offer_world_potion_damage_all_02")
					ReplacePayCurrency(offer.BuyRequirements, "lucky_coin", "gold", 350f);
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

			if (lc <= 5f)
				ReplacePayCurrency(g.BuyRequirements, "lucky_coin", "gold", 150f);
			else if (lc <= 50f)
				ReplacePayCurrency(g.BuyRequirements, "lucky_coin", "gold", 1200f);
			else
				ReplacePayCurrency(g.BuyRequirements, "lucky_coin", "gold", 1500f);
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
			if (setEntry == null || setEntry.Probability >= 15f)
				continue;

			var targetSetProb = lt.NameId.Contains("riot") ? 30f : 15f;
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
			if (h.CooldownInSeconds > 0 && h.NameId != null && h.NameId.Contains("dungeon"))
			{
				h.CooldownInSeconds = 0;
			}
		}
	}

	private static void PatchExperienceCurves(IBalancingDataLoaderService service)
	{
		var levels = service.GetBalancingDataList<ExperienceLevelBalancingData>() as List<ExperienceLevelBalancingData>;
		if (levels != null)
		{
			foreach (var lv in levels)
			{
				if (lv.Experience > 0)
					lv.Experience = Math.Max(20, (int)Math.Round(lv.Experience * 0.65f));
			}
		}

		var mastery = service.GetBalancingDataList<ExperienceMasteryBalancingData>() as List<ExperienceMasteryBalancingData>;
		if (mastery != null)
		{
			foreach (var m in mastery)
			{
				if (m.Experience > 0)
					m.Experience = Math.Max(10, (int)Math.Round(m.Experience * 0.25f));
			}
		}
	}

	private static void PatchEnchanting(IBalancingDataLoaderService service)
	{
		var list = service.GetBalancingDataList<EnchantingBalancingData>() as List<EnchantingBalancingData>;
		if (list == null) return;

		foreach (var e in list)
		{
			HalveEnchantCosts(e.BuyRequirements);
			HalveEnchantCosts(e.BuyRequirementsSet);
			if (e.SkipCostRequirement != null)
			{
				foreach (var sk in e.SkipCostRequirement)
				{
					if (sk.RequirementType == RequirementType.PayItem && sk.NameId == "lucky_coin")
					{
						sk.NameId = "gold";
						sk.Value = Math.Max(25f, sk.Value * 2f);
					}
				}
			}
		}
	}

	private static void HalveEnchantCosts(List<Requirement> reqs)
	{
		if (reqs == null) return;
		foreach (var r in reqs)
		{
			if (r.RequirementType == RequirementType.PayItem && (r.NameId == "gold" || r.NameId == "shard"))
			{
				r.Value = Math.Max(1f, (float)Math.Ceiling(r.Value * 0.5f));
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

			foreach (var entry in lt.LootTableEntries)
			{
				if (entry.NameId == "gold" && !id.Contains("shop"))
				{
					entry.BaseValue = Math.Max(1, (int)Math.Round(entry.BaseValue * 2.5f));
				}
				else if (entry.NameId == "lucky_coin" && id.Contains("goldenpig"))
				{
					entry.BaseValue = Math.Max(10, entry.BaseValue * 5);
				}
			}

			// Add Shards & Friendship Essence to Dungeon and Cave Boss wheels so endgame materials drop offline
			if ((id.Contains("wheel_dungeon") || (id.Contains("cave") && id.Contains("boss"))) &&
			    !lt.LootTableEntries.Any(e => e.NameId == "shard"))
			{
				lt.LootTableEntries.Add(new LootTableEntry
				{
					NameId = "shard",
					Probability = 0.5f,
					BaseValue = 3,
					Span = 2
				});
				lt.LootTableEntries.Add(new LootTableEntry
				{
					NameId = "friendship_essence",
					Probability = 0.5f,
					BaseValue = 2,
					Span = 1
				});
			}
		}
	}

	private static void SetPayGold(Requirement req, float goldAmount)
	{
		if (req == null) return;
		req.RequirementType = RequirementType.PayItem;
		req.NameId = "gold";
		req.Value = goldAmount;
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
