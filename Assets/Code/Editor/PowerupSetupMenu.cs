using MergingBlocks.Game.Level;
using MergingBlocks.Game.UI;
using MergingBlocks.Services.Powerups;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MergingBlocks.Editor
{
    // Sets up the game scene's buttons, building from what the scene already has so they keep the
    // game's look (font, two-layer outline):
    //   - a Hint and a Fresh Tray button side by side under the tray, anchored to the bottom of the screen, cloned from the back button
    //     and wired to a PowerupBarView;
    //   - a reward line on the result card, cloned from the message text;
    //   - lightbulb and refresh icons, preserving their circular aspect inside the powerup hit areas,
    //     each with a small red count badge on the icon's top-right;
    //   - chunky pill buttons for the result card's "Next level" and "Menu" actions;
    //   - the round icon buttons (back, settings) at their true square size, so they are not squashed.
    // Safe to run again: it adds only what is missing, then re-applies sizes and art. Powerup buttons
    // that already exist keep wherever they were moved to.
    public static class PowerupSetupMenu
    {
        private const string ScenePath = "Assets/Scenes/GameScene.unity";
        private const string ArtFolder = "Assets/Art/UI/";
        private const string UndoName = "Set Up Game Buttons";

        // The play button is 560x240 on the menu.
        private const float PillAspect = 560f / 240f;
        private const float IconButtonSize = 110f;

        private const float PowerupWidth = 320f;
        private const float PowerupX = 200f;
        // Centre of the band GamePresenter keeps clear under the tray. PowerupBarView re-applies it at
        // runtime, so this only keeps the scene view honest.
        private const float PowerupY = HudLayout.PowerupCenterY;

        // Result card, top to bottom under the mascot (which ends at about y -167). The menu button
        // stays where the scene has it, below the card.
        private const float MessageY = -245f;
        private const float MessageHeight = 130f;
        private const float RewardY = -350f;
        private const float RewardHeight = 70f;
        private const float PrimaryWidth = 560f;
        private const float PrimaryY = -530f;
        private const float MenuWidth = 380f;

        private const string BadgeName = "Badge";
        private const string BadgeSpritePath = "Assets/Art/Placeholder/Circle.png";
        private const float BadgeSize = 60f;

        // How far out along the icon's diagonal the badge's centre sits, as a share of the radius.
        private const float BadgeOffset = 0.72f;

        private static readonly Color BadgeColor = new Color32(0xFF, 0x4A, 0x2E, 0xFF);
        private static readonly Color RewardColor = new Color32(0xFC, 0xDE, 0x26, 0xFF);

        [MenuItem("Window/Merging Blocks/Add Powerup Buttons")]
        public static void SetUpGameButtons()
        {
            if (!OpenGameScene(out Scene scene))
            {
                return;
            }

            Canvas canvas = Object.FindAnyObjectByType<Canvas>(FindObjectsInactive.Include);
            ResultView result = Object.FindAnyObjectByType<ResultView>(FindObjectsInactive.Include);
            Transform backButton = canvas != null ? FindChild(canvas.transform, "BackButton") : null;
            if (canvas == null || result == null || backButton == null)
            {
                EditorUtility.DisplayDialog("Game buttons",
                    "GameScene is missing its Canvas, ResultView or BackButton.", "OK");
                return;
            }

            PowerupBarView bar = Object.FindAnyObjectByType<PowerupBarView>(FindObjectsInactive.Include);
            if (bar == null)
            {
                bar = CreateBar(canvas.transform, result.transform, backButton);
                foreach (PowerupButtonView button in bar.GetComponentsInChildren<PowerupButtonView>(true))
                {
                    float x = button.Powerup == Powerup.Hint ? -PowerupX : PowerupX;
                    Place(button.transform, new Vector2(0.5f, 0f), new Vector2(x, PowerupY), Pill(PowerupWidth));
                }
            }

            foreach (PowerupButtonView button in bar.GetComponentsInChildren<PowerupButtonView>(true))
            {
                Resize(button.transform, Pill(PowerupWidth));
                SetSprite(button.gameObject, $"{button.Powerup}Button", preserveAspect: true);
                AddBadge(button);
            }

            LayOutResultCard(result);

            // Round icons at their true size. The settings button is a prefab instance whose size this
            // scene overrides, so it is resized here, not in the prefab.
            Resize(backButton, Vector2.one * IconButtonSize);
            Transform settingsButton = FindChild(canvas.transform, "SettingsButton");
            if (settingsButton != null)
            {
                Resize(settingsButton, Vector2.one * IconButtonSize);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[PowerupSetupMenu] Game scene buttons set up.");
        }

        private static bool OpenGameScene(out Scene scene)
        {
            scene = SceneManager.GetActiveScene();
            if (scene.path == ScenePath)
            {
                return true;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return false;
            }

            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            return scene.IsValid();
        }

        private static PowerupBarView CreateBar(Transform canvas, Transform resultPanel, Transform template)
        {
            GameObject barObject = new GameObject("PowerupBar", typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(barObject, UndoName);
            RectTransform rect = (RectTransform)barObject.transform;
            rect.SetParent(canvas, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            // Under the result panel, so the panel still covers the buttons when the level ends.
            rect.SetSiblingIndex(resultPanel.GetSiblingIndex());

            PowerupBarView bar = barObject.AddComponent<PowerupBarView>();
            bar.SetButtons(new[]
            {
                CreateButton(template, rect, Powerup.Hint),
                CreateButton(template, rect, Powerup.FreshTray)
            });
            EditorUtility.SetDirty(bar);
            return bar;
        }

        private static PowerupButtonView CreateButton(Transform template, Transform parent, Powerup powerup)
        {
            GameObject copy = Object.Instantiate(template.gameObject, parent, false);
            Undo.RegisterCreatedObjectUndo(copy, UndoName);
            copy.name = powerup + "Button";

            Button button = copy.GetComponent<Button>();
            for (int i = button.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
            {
                UnityEditor.Events.UnityEventTools.RemovePersistentListener(button.onClick, i);
            }

            TMP_Text label = FrontText(copy.transform);
            if (label != null)
            {
                label.text = $"{PowerupRewards.DisplayName(powerup)} ×1";
            }

            // Not `??`: a missing component is a Unity "fake null" in the editor, which `??` treats as set.
            CanvasGroup group = copy.GetComponent<CanvasGroup>();
            if (group == null)
            {
                group = copy.AddComponent<CanvasGroup>();
            }

            PowerupButtonView view = copy.AddComponent<PowerupButtonView>();
            view.Init(powerup, button, label, group);
            EditorUtility.SetDirty(view);
            return view;
        }

        // A red circle on the icon's top-right holding the count. The button's own label (and its
        // outline layer) moves into it, so the count keeps the game's text look.
        private static void AddBadge(PowerupButtonView button)
        {
            RectTransform buttonRect = (RectTransform)button.transform;
            Transform badgeTransform = buttonRect.Find(BadgeName);
            if (badgeTransform == null)
            {
                GameObject created = new GameObject(BadgeName, typeof(RectTransform), typeof(Image));
                Undo.RegisterCreatedObjectUndo(created, UndoName);
                badgeTransform = created.transform;
                badgeTransform.SetParent(buttonRect, false);
            }

            // The icon keeps its aspect, so it is a circle as wide as the rect's shorter side.
            float iconRadius = Mathf.Min(buttonRect.sizeDelta.x, buttonRect.sizeDelta.y) * 0.5f;
            RectTransform badge = (RectTransform)badgeTransform;
            Undo.RecordObject(badge, UndoName);
            badge.anchorMin = badge.anchorMax = badge.pivot = new Vector2(0.5f, 0.5f);
            badge.anchoredPosition = Vector2.one * iconRadius * BadgeOffset;
            badge.sizeDelta = Vector2.one * BadgeSize;
            badge.SetAsLastSibling();

            Image circle = badge.GetComponent<Image>();
            Undo.RecordObject(circle, UndoName);
            circle.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(BadgeSpritePath);
            circle.color = BadgeColor;
            circle.raycastTarget = false;

            TMP_Text label = FrontText(button.transform);
            if (label != null)
            {
                TextBackLayer back = TextBackLayer.Find(label);
                if (back != null)
                {
                    MoveIntoBadge(back.transform, badge);
                }

                MoveIntoBadge(label.transform, badge);

                Undo.RecordObject(label, UndoName);
                label.text = "1";
                label.alignment = TextAlignmentOptions.Center;
                label.enableAutoSizing = true;
                label.fontSizeMin = 16f;
                label.fontSizeMax = 40f;
                label.raycastTarget = false;
                EditorUtility.SetDirty(label);
            }

            Undo.RecordObject(button, UndoName);
            button.SetBadge(badge.gameObject, label);
            EditorUtility.SetDirty(button);
        }

        // Re-parents a label into the badge, switched on and filling it (a little inset for the outline).
        private static void MoveIntoBadge(Transform text, RectTransform badge)
        {
            if (text.parent != badge)
            {
                Undo.SetTransformParent(text, badge, UndoName);
            }

            Undo.RecordObject(text.gameObject, UndoName);
            text.gameObject.SetActive(true);

            RectTransform rect = (RectTransform)text;
            Undo.RecordObject(rect, UndoName);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = new Vector2(6f, 6f);
            rect.offsetMax = new Vector2(-6f, -4f);
            rect.localScale = Vector3.one;
            rect.SetAsLastSibling();
        }

        private static void LayOutResultCard(ResultView result)
        {
            Transform message = FindChild(result.transform, "Message");
            TMP_Text front = message != null ? message.GetComponent<TMP_Text>() : null;
            if (front != null)
            {
                Place(front.transform, null, new Vector2(0f, MessageY),
                    new Vector2(front.rectTransform.sizeDelta.x, MessageHeight));

                Transform reward = FindChild(result.transform, "Reward");
                if (reward == null)
                {
                    reward = CreateRewardLine(result, front);
                }

                Place(reward, null, new Vector2(0f, RewardY), new Vector2(front.rectTransform.sizeDelta.x, RewardHeight));
            }
            else
            {
                Debug.LogWarning("[PowerupSetupMenu] No Message text on the result card; the reward will be " +
                                 "added to the message instead.");
            }

            Transform primary = FindChild(result.transform, "PrimaryButton");
            if (primary != null)
            {
                Place(primary, null, new Vector2(0f, PrimaryY), Pill(PrimaryWidth));
            }

            Transform menu = FindChild(result.transform, "MenuButton");
            if (menu != null)
            {
                Resize(menu, Pill(MenuWidth));
                SetSprite(menu.gameObject, "MenuPillButton");
            }
        }

        private static Transform CreateRewardLine(ResultView result, TMP_Text front)
        {
            TextBackLayer back = TextBackLayer.Find(front);

            TMP_Text rewardFront = Object.Instantiate(front, front.transform.parent, false);
            Undo.RegisterCreatedObjectUndo(rewardFront.gameObject, UndoName);
            rewardFront.name = "Reward";
            rewardFront.color = RewardColor;
            rewardFront.text = "+1 Hint";
            rewardFront.transform.SetSiblingIndex(front.transform.GetSiblingIndex() + 1);

            if (back != null)
            {
                TextBackLayer rewardBack = Object.Instantiate(back, back.transform.parent, false);
                Undo.RegisterCreatedObjectUndo(rewardBack.gameObject, UndoName);
                rewardBack.name = "Reward Back";
                rewardBack.Front = rewardFront;

                // Drawn just before its front, like every other back layer.
                rewardBack.transform.SetSiblingIndex(rewardFront.transform.GetSiblingIndex());
                EditorUtility.SetDirty(rewardBack);
            }

            Undo.RecordObject(result, UndoName);
            result.SetReward(rewardFront);
            EditorUtility.SetDirty(result);
            return rewardFront.transform;
        }

        private static Vector2 Pill(float width) => new Vector2(width, Mathf.Round(width / PillAspect));

        // Moves and sizes a rect, re-anchoring it first when `anchor` is given.
        private static void Place(Transform target, Vector2? anchor, Vector2 position, Vector2 size)
        {
            RectTransform rect = (RectTransform)target;
            Undo.RecordObject(rect, UndoName);
            if (anchor.HasValue)
            {
                rect.anchorMin = anchor.Value;
                rect.anchorMax = anchor.Value;
                rect.pivot = new Vector2(0.5f, 0.5f);
            }

            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static void Resize(Transform target, Vector2 size)
        {
            RectTransform rect = (RectTransform)target;
            Undo.RecordObject(rect, UndoName);
            rect.sizeDelta = size;
        }

        private static void SetSprite(GameObject button, string spriteName, bool preserveAspect = false)
        {
            Image image = button.GetComponent<Image>();
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtFolder}{spriteName}.png");
            if (image == null || sprite == null)
            {
                Debug.LogWarning($"[PowerupSetupMenu] No {spriteName}.png sprite or Image on {button.name}; kept its art.");
                return;
            }

            Undo.RecordObject(image, UndoName);
            image.sprite = sprite;
            image.type = Image.Type.Simple;
            image.preserveAspect = preserveAspect;
            EditorUtility.SetDirty(image);
        }

        // The text that code writes to: the one that is not a back layer.
        private static TMP_Text FrontText(Transform root)
        {
            foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
            {
                if (text.GetComponent<TextBackLayer>() == null)
                {
                    return text;
                }
            }

            return null;
        }

        private static Transform FindChild(Transform root, string name)
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == name)
                {
                    return child;
                }
            }

            return null;
        }
    }
}
