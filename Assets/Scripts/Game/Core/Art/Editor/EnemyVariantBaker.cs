using System.Collections.Generic;
using System.IO;
using Game.Combat;
using Game.World;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEngine;

namespace Game.Core
{
    public static class EnemyVariantBaker
    {
        private const string PrefabRoot = "Assets/Prefabs/";

        private const string DataRoot = "Assets/GameData/";

        private const string GroupName = "GamePrefab_Character";

        [MenuItem("Tools/BC Combat/Bake Enemy Variant Prefabs")]
        public static void BakeAll()
        {
            var enemyPath = new Dictionary<string, string>();
            foreach (var row in Rows("EnemyData"))
            {
                var path = (string)row["PrefabPath"];
                if (string.IsNullOrEmpty(path) == false)
                {
                    enemyPath[(string)row["EnemyType"]] = path;
                }
            }
            var count = 0;
            foreach (var row in Rows("EnemyColorData"))
            {
                var type = (string)row["EnemyType"];
                if (BakeNormal((string)row["PrefabPath"]))
                {
                    count++;
                    continue;
                }
                var color = (string)row["DragonColorType"];
                var left = (string)row["WingLeftSpritePath"];
                var right = (string)row["WingRightSpritePath"];
                var parts = new Parts
                {
                    Body = Sprite((string)row["BodySpritePath"]),
                    Left = string.IsNullOrEmpty(left) ? null : Sprite(left),
                    Right = string.IsNullOrEmpty(right) ? null : Sprite(right),
                };
                var yellow = false;
                Vector2 wing = default;
                if (color == "Yellow")
                {
                    yellow = EnemyPartOffsets.TryGetYellowWing(ParseType(type), out wing);
                }
                Bake(enemyPath[type], (string)row["PrefabPath"], parts, yellow ? (Vector2?)wing : null);
                count++;
            }
            foreach (var row in Rows("ZoneSignatureEnemyData"))
            {
                if (BakeNormal((string)row["PrefabPath"]))
                {
                    count++;
                }
            }
            foreach (var row in Rows("BombData"))
            {
                var parts = new Parts { Body = Sprite((string)row["SpritePath"]) };
                Bake(enemyPath["Bomb"], EnemyVariants.Path(enemyPath["Bomb"], EnemyType.Bomb, (string)row["BombType"]), parts, null);
                count++;
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[EnemyVariantBaker] 변형 프리팹 " + count + "개를 구웠다");
        }

        private static readonly Dictionary<string, string[]> NormalKinds = new Dictionary<string, string[]>
        {
            { "SniperDragon", new[] { "ad", "Normal_SniperDragon" } },
            { "AssassinDragon", new[] { "sin", "Normal_AssassinDragon" } },
        };

        private static readonly Dictionary<string, string> ColorElements = new Dictionary<string, string>
        {
            { "red", "fire" },
            { "green", "leaf" },
            { "brown", "stone" },
            { "yellow", "thunder" },
            { "blue", "water" },
        };

        private const string WingFolder = "Assets/_Art/Enemy/Normal_Wings/";

        private const float WingCheekX = 0.51f;

        private const float WingScale = 1.1f;

        private static bool BakeNormal(string prefabPath)
        {
            if (string.IsNullOrEmpty(prefabPath) || prefabPath.StartsWith("Enemy/") == false)
            {
                return false;
            }
            var name = prefabPath.Substring(6);
            var cut = name.IndexOf('_');
            if (cut < 0 || NormalKinds.TryGetValue(name.Substring(0, cut), out var kind) == false)
            {
                return false;
            }
            var kindName = name.Substring(0, cut);
            if (ColorElements.TryGetValue(name.Substring(cut + 1).ToLowerInvariant(), out var element) == false)
            {
                return false;
            }
            var bodyAsset = "Assets/_Art/Enemy/" + kind[1] + "/m_" + element + "_" + kind[0] + ".png";
            var body = FirstSprite(bodyAsset);
            if (body == null)
            {
                return false;
            }
            var root = PrefabUtility.LoadPrefabContents(PrefabRoot + "Enemy/" + kindName + ".prefab");
            try
            {
                var visual = root.GetComponentInChildren<CharacterPartsVisual>(true);
                var so = new SerializedObject(visual);
                var bodyRenderer = (SpriteRenderer)so.FindProperty("_body").objectReferenceValue;
                var left = (SpriteRenderer)so.FindProperty("_wingLeft").objectReferenceValue;
                var right = (SpriteRenderer)so.FindProperty("_wingRight").objectReferenceValue;
                bodyRenderer.sprite = body;
                bodyRenderer.transform.localPosition = new Vector3(0f, 0f, bodyRenderer.transform.localPosition.z);
                left.sprite = FirstSprite(WingFolder + "m_wing_l.png");
                right.sprite = FirstSprite(WingFolder + "m_wing_r.png");
                var y = kind[0] == "ad" ? -0.09f : 0f;
                PlaceWing(left, -WingCheekX, y);
                PlaceWing(right, WingCheekX, y);
                PrefabUtility.SaveAsPrefabAsset(root, PrefabRoot + prefabPath + ".prefab");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            Register(PrefabRoot + prefabPath + ".prefab", prefabPath);
            return true;
        }

        private static void PlaceWing(SpriteRenderer renderer, float x, float y)
        {
            var bone = renderer.transform.parent;
            bone.localPosition = new Vector3(x, y, bone.localPosition.z);
            renderer.transform.localPosition = new Vector3(0f, 0f, renderer.transform.localPosition.z);
            renderer.transform.localScale = new Vector3(WingScale, WingScale, 1f);
        }

        private static Sprite FirstSprite(string assetPath)
        {
            var all = AssetDatabase.LoadAllAssetsAtPath(assetPath);
            for(int i = 0; i < all.Length; ++i)
            {
                if (all[i] is Sprite sprite)
                {
                    return sprite;
                }
            }
            return null;
        }

        private struct Parts
        {
            public Sprite Body;

            public Sprite Left;

            public Sprite Right;
        }

        private static IEnumerable<JToken> Rows(string name)
        {
            var root = JToken.Parse(File.ReadAllText(DataRoot + name + ".json"));
            return root is JArray array ? array : root.First.First;
        }

        private static EnemyType ParseType(string name)
        {
            return (EnemyType)global::System.Enum.Parse(typeof(EnemyType), name);
        }

        private static Sprite TryFirst(params string[] paths)
        {
            for(int i = 0; i < paths.Length; ++i)
            {
                var sprite = FindSprite(paths[i]);
                if (sprite != null)
                {
                    return sprite;
                }
            }
            return null;
        }

        private static Sprite Sprite(string path)
        {
            var sprite = FindSprite(path);
            if (sprite == null)
            {
                Debug.LogError("[EnemyVariantBaker] 그림이 없다: " + path);
            }
            return sprite;
        }

        private static Sprite FindSprite(string path)
        {
            var slash = path.LastIndexOf('/');
            var name = path.Substring(slash + 1);
            var owner = path.Substring(0, slash);
            var folder = owner.StartsWith("Enemy") ? owner.Substring(5) : owner;
            var guids = AssetDatabase.FindAssets(name + " t:Sprite");
            for(int i = 0; i < guids.Length; ++i)
            {
                var assetPath = AssetDatabase.GUIDToAssetPath(guids[i]);
                if (assetPath.Contains("/" + folder + "/") == false && assetPath.Contains("_" + folder + "/") == false)
                {
                    continue;
                }
                var all = AssetDatabase.LoadAllAssetsAtPath(assetPath);
                for(int k = 0; k < all.Length; ++k)
                {
                    if (all[k] is Sprite sprite && sprite.name == name)
                    {
                        return sprite;
                    }
                }
            }
            return null;
        }

        private static void Bake(string basePath, string variantPath, Parts parts, Vector2? wingCenter)
        {
            var source = PrefabRoot + basePath + ".prefab";
            var target = PrefabRoot + variantPath + ".prefab";
            var root = PrefabUtility.LoadPrefabContents(source);
            try
            {
                var visual = root.GetComponentInChildren<CharacterPartsVisual>(true);
                var so = new SerializedObject(visual);
                var body = (SpriteRenderer)so.FindProperty("_body").objectReferenceValue;
                var left = (SpriteRenderer)so.FindProperty("_wingLeft").objectReferenceValue;
                var right = (SpriteRenderer)so.FindProperty("_wingRight").objectReferenceValue;
                Place(body, parts.Body, false);
                Place(left, parts.Left, true);
                Place(right, parts.Right, true);
                if (wingCenter.HasValue)
                {
                    WingCenter(left, right, wingCenter.Value);
                }
                PrefabUtility.SaveAsPrefabAsset(root, target);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            Register(target, variantPath);
        }

        private static void Place(SpriteRenderer renderer, Sprite sprite, bool wing)
        {
            renderer.sprite = sprite;
            if (sprite == null || EnemyPartOffsets.TryGet(sprite.name, out var pixels) == false)
            {
                return;
            }
            var node = renderer.transform;
            if (wing)
            {
                var bone = node.parent;
                bone.localPosition = new Vector3(pixels.x * 0.01f, pixels.y * 0.01f, bone.localPosition.z);
                node.localPosition = new Vector3(0f, 0f, node.localPosition.z);
            }
            else
            {
                node.localPosition = new Vector3(pixels.x * 0.01f, pixels.y * 0.01f, node.localPosition.z);
            }
        }

        private static void WingCenter(SpriteRenderer left, SpriteRenderer right, Vector2 pixels)
        {
            var lb = left.transform.parent.localPosition;
            var rb = right.transform.parent.localPosition;
            var lp = left.transform.localPosition;
            var rp = right.transform.localPosition;
            left.transform.localPosition = new Vector3(-pixels.x * 0.01f - lb.x, pixels.y * 0.01f + lp.y, lp.z);
            right.transform.localPosition = new Vector3(pixels.x * 0.01f - rb.x, pixels.y * 0.01f + rp.y, rp.z);
        }

        private static void Register(string assetPath, string prefabPath)
        {
            var settings = AddressableAssetSettingsDefaultObject.Settings;
            var group = settings.FindGroup(GroupName);
            var entry = settings.CreateOrMoveEntry(AssetDatabase.AssetPathToGUID(assetPath), group);
            entry.address = CharacterLoader.ToAddress(prefabPath);
        }
    }
}
