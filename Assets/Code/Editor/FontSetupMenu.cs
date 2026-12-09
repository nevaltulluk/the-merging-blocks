using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;
using MergingBlocks.Game.UI;

namespace MergingBlocks.Editor
{
    // Builds the game font (Chiron GoRound TC ExtraBold) as a TextMeshPro asset and styles every text in the
    // prefabs and scenes as two layers, so the letters stay crisp however thick the outline is:
    //   back  - a copy of the text (TextBackLayer, the previous sibling) whose face is dilated in the edge
    //           colour, with a drop shadow straight down: the thick outline.
    //   front - the text itself: clean letters with a thin outline a little lighter than the edge.
    // Three looks:
    //   Header - white letters (titles, big numbers).
    //   Body   - pale pink letters with a thinner outline (labels on panels).
    //   Button - cream letters with the thickest outline and deepest shadow, so they look raised.
    // The edge colour is a deep shade of the sprite the text sits on, read from the art itself, so a label on
    // the green button gets a dark green edge and text on a blue popup a dark blue one. Each look + edge pair is a front and a back material next to the font asset; they also show in the
    // text's Material Preset dropdown. Safe to run again: it reuses what already exists.
    public static class FontSetupMenu
    {
        private const string Folder = "Assets/Art/Fonts/";
        private const string FontName = "ChironGoRoundTC-ExtraBold";
        private const string SourcePath = Folder + FontName + ".ttf";
        private const string AssetPath = Folder + FontName + " SDF.asset";
        private const string GameFeelPath = "Assets/Data/GameFeel.asset";
        private const string TmpSettingsPath = "Assets/TextMesh Pro/Resources/TMP Settings.asset";

        // Wide padding leaves room in the distance field for the edge and shadow.
        private const int SamplingPointSize = 90;
        private const int AtlasPadding = 18;
        private const int AtlasSize = 2048;

        // Header and body text bigger than this is treated as a header.
        private const float HeaderMinSize = 80f;

        private const string Characters =
            " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~" +
            "çğıöşüÇĞİÖŞÜ×•…";

        private enum Role
        {
            Header,
            Body,
            Button,
        }

        private readonly struct Look
        {
            public readonly Color Face;
            public readonly float FrontDilate;
            public readonly float FrontEdgeWidth;
            public readonly float BackDilate;
            public readonly float ShadowDrop;

            public Look(Color face, float frontDilate, float frontEdgeWidth, float backDilate, float shadowDrop)
            {
                Face = face;
                FrontDilate = frontDilate;
                FrontEdgeWidth = frontEdgeWidth;
                BackDilate = backDilate;
                ShadowDrop = shadowDrop;
            }
        }

        private static readonly Dictionary<Role, Look> Looks = new Dictionary<Role, Look>
        {
            { Role.Header, new Look(new Color(1f, 1f, 1f), 0f, 0.12f, 0.55f, 0.45f) },
            { Role.Body, new Look(new Color(1f, 0.9f, 0.96f), 0f, 0.1f, 0.42f, 0.35f) },
            { Role.Button, new Look(new Color(1f, 0.97f, 0.86f), 0f, 0.12f, 0.62f, 0.55f) },
        };

        // How much of the way from the edge colour to white the thin front outline is.
        private const float FrontEdgeLighten = 0.3f;

        // The edge is a deep shade of the colour of whatever the text sits on: the body colour of the nearest
        // sprite behind it (as tinted by its Image), taken just inside the rim so a gold frame or an icon in the
        // middle does not count. Text with nothing behind it sits on the dark board and gets navy.
        private const string DefaultEdgeName = "Navy";
        private static readonly Color DefaultEdge = new Color(0.09f, 0.1f, 0.33f);

        // Brightness of the edge relative to the body colour, and the extra saturation that keeps it rich.
        private const float EdgeValue = 0.38f;
        private const float EdgeSaturation = 1.1f;

        // Where the body colour is read, as fractions of the sprite: thin strips just inside the left and right
        // rims, around the middle height.
        private static readonly Rect[] BodySamples =
        {
            new Rect(0.16f, 0.4f, 0.06f, 0.2f),
            new Rect(0.78f, 0.4f, 0.06f, 0.2f),
        };

        private readonly struct Edge
        {
            public readonly string Name;
            public readonly Color Colour;

            public Edge(string name, Color colour)
            {
                Name = name;
                Colour = colour;
            }
        }

        [MenuItem("Window/Merging Blocks/Apply Game Font")]
        public static void Run()
        {
            TMP_FontAsset fontAsset = LoadOrCreateFontAsset();
            if (fontAsset == null)
            {
                return;
            }

            // New texts start as clean headers on navy.
            ConfigureFront(fontAsset.material, Looks[Role.Header], DefaultEdge);
            EditorUtility.SetDirty(fontAsset.material);
            EditorUtility.SetDirty(fontAsset);

            Dictionary<string, Material> materials = new Dictionary<string, Material>();
            BodyColours.Clear();
            EdgeOverrides.Clear();
            int prefabTexts = ApplyToPrefabs(fontAsset, materials);
            int sceneTexts = ApplyToScenes(fontAsset, materials);
            DeleteUnusedStyles(fontAsset, materials);
            SetObjectField(GameFeelPath, "_comboFont", fontAsset);
            SetObjectField(TmpSettingsPath, "m_defaultFontAsset", fontAsset);
            AssetDatabase.SaveAssets();

            Debug.Log($"[{nameof(FontSetupMenu)}] Game font applied to {prefabTexts} prefab texts and " +
                      $"{sceneTexts} scene texts, using {materials.Count} styles.");
        }

        private static TMP_FontAsset LoadOrCreateFontAsset()
        {
            TMP_FontAsset existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetPath);
            if (existing != null)
            {
                return existing;
            }

            Font source = AssetDatabase.LoadAssetAtPath<Font>(SourcePath);
            if (source == null)
            {
                Debug.LogError($"[{nameof(FontSetupMenu)}] No font at {SourcePath}.");
                return null;
            }

            TMP_FontAsset asset = TMP_FontAsset.CreateFontAsset(source, SamplingPointSize, AtlasPadding,
                GlyphRenderMode.SDFAA, AtlasSize, AtlasSize, AtlasPopulationMode.Dynamic, false);
            asset.name = FontName + " SDF";
            if (!asset.TryAddCharacters(Characters, out string missing) && !string.IsNullOrEmpty(missing))
            {
                Debug.LogWarning($"[{nameof(FontSetupMenu)}] The font has no glyphs for: {missing}");
            }

            AssetDatabase.CreateAsset(asset, AssetPath);
            asset.atlasTexture.name = asset.name + " Atlas";
            asset.material.name = asset.name + " Material";
            AssetDatabase.AddObjectToAsset(asset.atlasTexture, asset);
            AssetDatabase.AddObjectToAsset(asset.material, asset);

            // The atlas is baked now; a static asset keeps it from growing and churning in source control.
            asset.atlasPopulationMode = AtlasPopulationMode.Static;
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(AssetPath);
            return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetPath);
        }

        private static Material StyleMaterial(TMP_FontAsset fontAsset, Role role, Edge edge, bool back,
            Dictionary<string, Material> made)
        {
            string key = back ? $"{role} {edge.Name} Back" : $"{role} {edge.Name}";
            if (made.TryGetValue(key, out Material material))
            {
                return material;
            }

            string path = $"{Folder}{fontAsset.name} {key}.mat";
            material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(fontAsset.material);
                AssetDatabase.CreateAsset(material, path);
            }
            else
            {
                material.shader = fontAsset.material.shader;
                material.CopyPropertiesFromMaterial(fontAsset.material);
            }

            if (back)
            {
                ConfigureBack(material, Looks[role], edge.Colour);
            }
            else
            {
                ConfigureFront(material, Looks[role], edge.Colour);
            }

            EditorUtility.SetDirty(material);
            made[key] = material;
            return material;
        }

        // The front: clean letters with a thin outline slightly lighter than the edge, no shadow.
        private static void ConfigureFront(Material material, Look look, Color edge)
        {
            material.SetColor(ShaderUtilities.ID_FaceColor, look.Face);
            material.SetFloat(ShaderUtilities.ID_FaceDilate, look.FrontDilate);
            material.SetColor(ShaderUtilities.ID_OutlineColor, Color.Lerp(edge, Color.white, FrontEdgeLighten));
            material.SetFloat(ShaderUtilities.ID_OutlineWidth, look.FrontEdgeWidth);
            material.DisableKeyword(ShaderUtilities.Keyword_Underlay);
            material.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0f);
            material.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, 0f);
            ShaderUtilities.UpdateShaderRatios(material);
        }

        // The back: the face itself dilated in the edge colour, plus the same shape dropped straight down
        // as the shadow.
        private static void ConfigureBack(Material material, Look look, Color edge)
        {
            material.SetColor(ShaderUtilities.ID_FaceColor, edge);
            material.SetFloat(ShaderUtilities.ID_FaceDilate, look.BackDilate);
            material.SetFloat(ShaderUtilities.ID_OutlineWidth, 0f);
            material.EnableKeyword(ShaderUtilities.Keyword_Underlay);
            material.SetColor(ShaderUtilities.ID_UnderlayColor, edge);
            material.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0f);
            material.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -look.ShadowDrop);
            material.SetFloat(ShaderUtilities.ID_UnderlayDilate, look.BackDilate);
            material.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0f);
            ShaderUtilities.UpdateShaderRatios(material);
        }

        private static int ApplyToPrefabs(TMP_FontAsset fontAsset, Dictionary<string, Material> made)
        {
            int count = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                List<SerializedObject> toggleViews = PrepareToggleLabels(root);
                int changed = Apply(root.GetComponentsInChildren<TMP_Text>(true), fontAsset, made);
                foreach (SerializedObject view in toggleViews)
                {
                    FillToggleStyles(view, fontAsset, made);
                    changed++;
                }

                if (changed > 0)
                {
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                    count += changed;
                }

                PrefabUtility.UnloadPrefabContents(root);
            }

            return count;
        }

        private static int ApplyToScenes(TMP_FontAsset fontAsset, Dictionary<string, Material> made)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                Debug.LogWarning($"[{nameof(FontSetupMenu)}] Scenes skipped: open scenes were not saved.");
                return 0;
            }

            SceneSetup[] setup = EditorSceneManager.GetSceneManagerSetup();
            int count = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scenes" }))
            {
                Scene scene = EditorSceneManager.OpenScene(AssetDatabase.GUIDToAssetPath(guid), OpenSceneMode.Single);
                List<TMP_Text> texts = new List<TMP_Text>();
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    texts.AddRange(root.GetComponentsInChildren<TMP_Text>(true));
                }

                int changed = Apply(texts, fontAsset, made);
                if (changed > 0)
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                    count += changed;
                }
            }

            if (setup.Length > 0)
            {
                EditorSceneManager.RestoreSceneManagerSetup(setup);
            }

            return count;
        }

        private static int Apply(IEnumerable<TMP_Text> texts, TMP_FontAsset fontAsset, Dictionary<string, Material> made)
        {
            // Collect first: making back layers adds texts to the hierarchy being walked.
            List<TMP_Text> fronts = new List<TMP_Text>();
            foreach (TMP_Text text in texts)
            {
                // Back layers are styled with their front; texts inside nested prefab instances follow their
                // own prefab, which is styled separately.
                if (text.GetComponent<TextBackLayer>() == null && !PrefabUtility.IsPartOfPrefabInstance(text))
                {
                    fronts.Add(text);
                }
            }

            int count = 0;
            foreach (TMP_Text front in fronts)
            {
                Role role = RoleOf(front);
                Edge edge = EdgeOf(front);
                Material frontMaterial = StyleMaterial(fontAsset, role, edge, false, made);
                Material backMaterial = StyleMaterial(fontAsset, role, edge, true, made);

                bool changed = false;
                bool bold = (front.fontStyle & FontStyles.Bold) != 0;
                if (front.font != fontAsset || front.fontSharedMaterial != frontMaterial || front.color != Color.white ||
                    bold)
                {
                    // The material carries the colour, so the text itself stays white. No faux bold: the font's
                    // own ExtraBold weight is used as drawn.
                    Undo.RecordObject(front, "Apply Game Font");
                    front.font = fontAsset;
                    front.fontSharedMaterial = frontMaterial;
                    front.color = Color.white;
                    front.fontStyle &= ~FontStyles.Bold;
                    EditorUtility.SetDirty(front);
                    changed = true;
                }

                TextBackLayer back = BackLayerOf(front);
                if (back == null)
                {
                    back = CreateBackLayer(front);
                    changed = true;
                }

                TMP_Text backText = back.GetComponent<TMP_Text>();
                // A back layer syncs itself as soon as it loads, so what is in memory can already differ from
                // what is saved without looking changed. Always write it back.
                Undo.RecordObject(backText, "Apply Game Font");
                backText.font = fontAsset;
                backText.fontSharedMaterial = backMaterial;
                backText.fontStyle = front.fontStyle;
                EditorUtility.SetDirty(backText);
                changed = true;

                if (changed)
                {
                    count++;
                }
            }

            return count;
        }

        // The back layer is the sibling just before the front, so it draws underneath.
        private static TextBackLayer BackLayerOf(TMP_Text front)
        {
            Transform parent = front.transform.parent;
            if (parent == null)
            {
                return null;
            }

            foreach (Transform sibling in parent)
            {
                TextBackLayer layer = sibling.GetComponent<TextBackLayer>();
                if (layer != null && layer.Front == front)
                {
                    if (sibling.GetSiblingIndex() != front.transform.GetSiblingIndex() - 1)
                    {
                        sibling.SetSiblingIndex(front.transform.GetSiblingIndex());
                    }

                    return layer;
                }
            }

            return null;
        }

        private static TextBackLayer CreateBackLayer(TMP_Text front)
        {
            GameObject go = new GameObject(front.name + " Back", typeof(RectTransform), typeof(TextMeshProUGUI),
                typeof(LayoutElement));
            go.layer = front.gameObject.layer;
            go.transform.SetParent(front.transform.parent, false);
            go.transform.SetSiblingIndex(front.transform.GetSiblingIndex());
            Undo.RegisterCreatedObjectUndo(go, "Apply Game Font");

            go.GetComponent<LayoutElement>().ignoreLayout = true;
            TMP_Text text = go.GetComponent<TMP_Text>();
            text.raycastTarget = false;
            text.text = front.text;
            text.alignment = front.alignment;
            text.fontSize = front.fontSize;

            TextBackLayer layer = go.AddComponent<TextBackLayer>();
            layer.Front = front;
            EditorUtility.SetDirty(go);
            return layer;
        }

        private static Role RoleOf(TMP_Text text)
        {
            if (text.GetComponentInParent<Button>(true) != null)
            {
                return Role.Button;
            }

            bool sizedAsHeader = text.enableAutoSizing ? text.fontSizeMax >= HeaderMinSize : text.fontSize >= HeaderMinSize;
            return text.name == "Title" || text.name == "Message" || text.name == "Number" || sizedAsHeader
                ? Role.Header
                : Role.Body;
        }

        // Texts whose edge is decided by something other than the art behind them, such as a toggle label
        // whose toggle is recoloured at runtime.
        private static readonly Dictionary<TMP_Text, Edge> EdgeOverrides = new Dictionary<TMP_Text, Edge>();

        // The settings toggles are white in the art and tinted On/Off by SettingsView at runtime. Their labels
        // are styled for On here (the default) and both styles are stored on the view to swap at runtime.
        private static List<SerializedObject> PrepareToggleLabels(GameObject root)
        {
            List<SerializedObject> views = new List<SerializedObject>();
            foreach (SettingsView view in root.GetComponentsInChildren<SettingsView>(true))
            {
                SerializedObject serialized = new SerializedObject(view);
                Edge on = ToggleEdge(serialized, "_onColor");
                foreach (string label in new[] { "_soundState", "_hapticsState" })
                {
                    if (serialized.FindProperty(label).objectReferenceValue is TMP_Text text)
                    {
                        EdgeOverrides[text] = on;
                    }
                }

                views.Add(serialized);
            }

            return views;
        }

        private static void FillToggleStyles(SerializedObject view, TMP_FontAsset fontAsset, Dictionary<string, Material> made)
        {
            foreach ((string colour, string style) in new[] { ("_onColor", "_onStyle"), ("_offColor", "_offStyle") })
            {
                Edge edge = ToggleEdge(view, colour);
                SerializedProperty property = view.FindProperty(style);
                property.FindPropertyRelative(nameof(TextStyle.Front)).objectReferenceValue =
                    StyleMaterial(fontAsset, Role.Button, edge, false, made);
                property.FindPropertyRelative(nameof(TextStyle.Back)).objectReferenceValue =
                    StyleMaterial(fontAsset, Role.Button, edge, true, made);
            }

            view.ApplyModifiedPropertiesWithoutUndo();
        }

        // A toggle's colour in one state: its sprite's body tinted by the view's colour for that state.
        private static Edge ToggleEdge(SerializedObject view, string colourField)
        {
            Color body = view.FindProperty(colourField).colorValue;
            string name = "Toggle";
            if (view.FindProperty("_soundBackground").objectReferenceValue is Image background &&
                background.sprite != null && TryBodyColour(background.sprite, out Color spriteBody))
            {
                body *= spriteBody;
                name = background.sprite.name;
            }

            body.a = 1f;
            return new Edge($"{name} {ColorUtility.ToHtmlStringRGB(body)}", Deepen(body));
        }

        // The nearest visible Image behind the text decides the edge; with none, the board's navy.
        private static Edge EdgeOf(TMP_Text text)
        {
            if (EdgeOverrides.TryGetValue(text, out Edge overridden))
            {
                return overridden;
            }

            for (Transform t = text.transform.parent; t != null; t = t.parent)
            {
                Image image = t.GetComponent<Image>();
                if (image == null || !image.enabled || image.color.a < 0.1f)
                {
                    continue;
                }

                Color body = image.color;
                string name = "Plain";
                if (image.sprite != null)
                {
                    if (!TryBodyColour(image.sprite, out Color spriteBody))
                    {
                        continue;
                    }

                    body *= spriteBody;
                    name = image.sprite.name;
                }

                return new Edge($"{name} {ColorUtility.ToHtmlStringRGB(body)}", Deepen(body));
            }

            return new Edge(DefaultEdgeName, DefaultEdge);
        }

        private static Color Deepen(Color body)
        {
            Color.RGBToHSV(body, out float h, out float s, out float v);
            return Color.HSVToRGB(h, Mathf.Clamp01(s * EdgeSaturation), v * EdgeValue);
        }

        private static readonly Dictionary<Sprite, Color?> BodyColours = new Dictionary<Sprite, Color?>();

        // Averages the opaque pixels in the body strips. Reads the source file, so the texture's import
        // settings (readable, compressed) do not matter.
        private static bool TryBodyColour(Sprite sprite, out Color body)
        {
            if (!BodyColours.TryGetValue(sprite, out Color? cached))
            {
                cached = ReadBodyColour(sprite);
                BodyColours[sprite] = cached;
            }

            body = cached ?? Color.clear;
            return cached.HasValue;
        }

        private static Color? ReadBodyColour(Sprite sprite)
        {
            string path = AssetDatabase.GetAssetPath(sprite.texture);
            if (string.IsNullOrEmpty(path) || !System.IO.File.Exists(path))
            {
                return null;
            }

            Texture2D source = new Texture2D(2, 2);
            try
            {
                if (!source.LoadImage(System.IO.File.ReadAllBytes(path)))
                {
                    return null;
                }

                // The sprite's rect is in imported-texture pixels; scale it onto the source file.
                float scaleX = (float)source.width / sprite.texture.width;
                float scaleY = (float)source.height / sprite.texture.height;
                Rect rect = sprite.rect;
                Color sum = Color.clear;
                int count = 0;
                foreach (Rect sample in BodySamples)
                {
                    int x0 = Mathf.FloorToInt((rect.x + sample.xMin * rect.width) * scaleX);
                    int x1 = Mathf.CeilToInt((rect.x + sample.xMax * rect.width) * scaleX);
                    int y0 = Mathf.FloorToInt((rect.y + sample.yMin * rect.height) * scaleY);
                    int y1 = Mathf.CeilToInt((rect.y + sample.yMax * rect.height) * scaleY);
                    for (int y = y0; y < y1; y++)
                    {
                        for (int x = x0; x < x1; x++)
                        {
                            Color pixel = source.GetPixel(x, y);
                            if (pixel.a > 0.9f)
                            {
                                sum += pixel;
                                count++;
                            }
                        }
                    }
                }

                if (count == 0)
                {
                    return null;
                }

                Color average = sum / count;
                average.a = 1f;
                return average;
            }
            finally
            {
                Object.DestroyImmediate(source);
            }
        }

        // Style materials from earlier runs that no text uses any more.
        private static void DeleteUnusedStyles(TMP_FontAsset fontAsset, Dictionary<string, Material> used)
        {
            HashSet<string> keep = new HashSet<string>();
            foreach (Material material in used.Values)
            {
                keep.Add(AssetDatabase.GetAssetPath(material));
            }

            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { Folder.TrimEnd('/') }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string file = System.IO.Path.GetFileNameWithoutExtension(path);
                bool isStyle = file.StartsWith(fontAsset.name + " Header ") || file.StartsWith(fontAsset.name + " Body ") ||
                               file.StartsWith(fontAsset.name + " Button ");
                if (isStyle && !keep.Contains(path))
                {
                    AssetDatabase.DeleteAsset(path);
                }
            }
        }

        private static void SetObjectField(string assetPath, string field, Object value)
        {
            Object target = AssetDatabase.LoadMainAssetAtPath(assetPath);
            if (target == null)
            {
                Debug.LogWarning($"[{nameof(FontSetupMenu)}] Nothing at {assetPath}; {field} not set.");
                return;
            }

            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(field);
            if (property == null)
            {
                Debug.LogWarning($"[{nameof(FontSetupMenu)}] {assetPath} has no field {field}.");
                return;
            }

            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
