using System.Collections.Generic;
using UnityEngine;

// ─────────────────────────────────────────────
//  ItemType — ScriptableObject blueprint for items
// ─────────────────────────────────────────────
[CreateAssetMenu(menuName = "MerchantVR/ItemType", fileName = "NewItemType")]
public class ItemType : ScriptableObject
{
    [Header("Identity")]
    public string       ItemTypeId;
    public string       DisplayName;
    public ItemCategory Category;
    public SocialTier   NativeTier;

    [Header("Economy")]
    public float BaseValue;
    public float WeightKg;

    [Header("Visuals")]
    public Sprite     Icon;
    public GameObject WorldPrefab;  // XRGrabInteractable prefab (Phase 5)

    [Header("Tells (for fake detection in Phase 4)")]
    public List<InspectionTell> RealTells;

    [Header("Audio")]
    public AudioClip HandleSound;
    public AudioClip WeighSound;

    // Factory helper used by DebugBootstrap
    public Item CreateInstance(ItemCondition condition = ItemCondition.Good) =>
        new Item(this, condition);
}
