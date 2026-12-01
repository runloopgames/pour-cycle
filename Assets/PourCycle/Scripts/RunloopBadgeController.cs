using System;
using UnityEngine;

namespace PourCycle
{
    public enum RunloopBadgeLevel
    {
        None = 0,
        Owner = 1,
        Certified = 2,
        Master = 3
    }

    public sealed class RunloopBadgeController : MonoBehaviour
    {
        private const int NotUnderTrialStatus = 2;
        private const float CelebrationDuration = 1.15f;

        private string saveKey;
        private Func<int> trialStatusProvider;
        private Func<bool> titleVisibleProvider;
        private Texture2D ownerTexture;
        private Texture2D certifiedTexture;
        private Texture2D masterTexture;
        private int currentLevel;
        private int celebrationLevel;
        private float celebrationUntil;
        private bool initialized;
        private bool expanded;
        private bool trialPreviewVisible;
        private Func<bool> stopTrialAction;

        public int CurrentLevel => currentLevel;
        public bool IsCelebrating => initialized && Time.unscaledTime < celebrationUntil;
        public bool TrialPreviewVisible => trialPreviewVisible;

        public static RunloopBadgeController Attach(
            GameObject host,
            string playerPrefsKey,
            Func<int> statusProvider,
            Func<bool> titleProvider)
        {
            RunloopBadgeController controller = host.GetComponent<RunloopBadgeController>();
            if (controller == null)
            {
                controller = host.AddComponent<RunloopBadgeController>();
            }

            controller.Initialize(playerPrefsKey, statusProvider, titleProvider);
            return controller;
        }

        public void Initialize(
            string playerPrefsKey,
            Func<int> statusProvider,
            Func<bool> titleProvider)
        {
            saveKey = playerPrefsKey;
            trialStatusProvider = statusProvider;
            titleVisibleProvider = titleProvider;
            ownerTexture = Resources.Load<Texture2D>("RunloopBadge/owner");
            certifiedTexture = Resources.Load<Texture2D>("RunloopBadge/certified");
            masterTexture = Resources.Load<Texture2D>("RunloopBadge/master");
            currentLevel = Mathf.Clamp(PlayerPrefs.GetInt(saveKey, 0), 0, 3);
            initialized = true;
            SyncOwnership();
        }

        public void SyncOwnership()
        {
            if (!initialized || currentLevel >= (int)RunloopBadgeLevel.Owner)
            {
                return;
            }

#if UNITY_IOS && !UNITY_EDITOR
            PromoteTo(RunloopBadgeLevel.Owner);
#elif UNITY_ANDROID && !UNITY_EDITOR
            int status = SafeTrialStatus();
            if (status == NotUnderTrialStatus)
            {
                PromoteTo(RunloopBadgeLevel.Owner);
            }
#endif
        }

        public bool PromoteTo(RunloopBadgeLevel target)
        {
            if (!initialized)
            {
                return false;
            }

            int requested = Mathf.Clamp((int)target, 0, 3);
            if (requested <= currentLevel)
            {
                return false;
            }

            if (requested > (int)RunloopBadgeLevel.Owner &&
                currentLevel < (int)RunloopBadgeLevel.Owner)
            {
                return false;
            }

            currentLevel = requested;
            PlayerPrefs.SetInt(saveKey, currentLevel);
            PlayerPrefs.Save();
            celebrationLevel = currentLevel;
            celebrationUntil = Time.unscaledTime + CelebrationDuration;
            expanded = false;
            return true;
        }

        public void ShowTrialOwnerPreview(Func<bool> stopAction)
        {
            if (!initialized || currentLevel >= (int)RunloopBadgeLevel.Owner)
            {
                return;
            }

            stopTrialAction = stopAction;
            trialPreviewVisible = true;
            expanded = false;
        }

        public bool ConfirmTrialPreview()
        {
            if (!trialPreviewVisible)
            {
                return false;
            }

            trialPreviewVisible = false;
            Func<bool> action = stopTrialAction;
            stopTrialAction = null;
            return action != null && action();
        }

        private int SafeTrialStatus()
        {
            try
            {
                return trialStatusProvider != null ? trialStatusProvider() : 0;
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[RunloopBadge] Trial status check failed: " + exception.Message);
                return 0;
            }
        }

        private void OnApplicationFocus(bool focused)
        {
            if (focused)
            {
                SyncOwnership();
            }
        }

        private void OnApplicationPause(bool paused)
        {
            if (!paused)
            {
                SyncOwnership();
            }
            else
            {
                PlayerPrefs.Save();
            }
        }

        private void OnGUI()
        {
            if (!initialized)
            {
                return;
            }

            int previousDepth = GUI.depth;
            GUI.depth = -1000;

            if (trialPreviewVisible)
            {
                DrawTrialPreview();
            }
            else if (IsCelebrating)
            {
                DrawCelebration();
            }
            else if (expanded)
            {
                DrawExpanded();
            }
            else if (titleVisibleProvider != null && titleVisibleProvider())
            {
                DrawTitleBadge();
            }

            GUI.depth = previousDepth;
        }

        private void DrawTitleBadge()
        {
            float size = Mathf.Clamp(Mathf.Min(Screen.width, Screen.height) * 0.15f, 76f, 132f);
            Rect badgeRect = new Rect(Screen.width - size - 16f, 16f, size, size);
            bool locked = currentLevel <= 0;
            DrawBadge(badgeRect, locked ? 1 : currentLevel, locked);

            if (GUI.Button(badgeRect, GUIContent.none, GUIStyle.none))
            {
                expanded = true;
            }

            if (locked)
            {
                GUIStyle lockedStyle = CenteredStyle(Mathf.RoundToInt(size * 0.13f), Color.white);
                Rect labelRect = new Rect(badgeRect.x, badgeRect.yMax - size * 0.24f, size, size * 0.2f);
                DrawLabelBacking(labelRect);
                GUI.Label(labelRect, "LOCKED", lockedStyle);
            }
        }

        private void DrawTrialPreview()
        {
            DrawDimmer();
            float badgeSize = Mathf.Clamp(Mathf.Min(Screen.width, Screen.height) * 0.58f, 250f, 520f);
            Rect badgeRect = new Rect(
                (Screen.width - badgeSize) * 0.5f,
                Mathf.Max(24f, (Screen.height - badgeSize) * 0.40f),
                badgeSize,
                badgeSize);
            DrawBadge(badgeRect, 1, true);

            GUIStyle lockedStyle = CenteredStyle(Mathf.RoundToInt(badgeSize * 0.09f), Color.white);
            Rect lockedRect = new Rect(badgeRect.x, badgeRect.yMax - badgeSize * 0.22f, badgeSize, badgeSize * 0.16f);
            DrawLabelBacking(lockedRect);
            GUI.Label(lockedRect, "LOCKED", lockedStyle);

            float buttonWidth = Mathf.Clamp(badgeSize * 0.72f, 210f, 360f);
            float buttonHeight = Mathf.Clamp(badgeSize * 0.13f, 52f, 72f);
            Rect arrowRect = new Rect((Screen.width - buttonWidth) * 0.5f, badgeRect.yMax + 4f, buttonWidth, 34f);
            GUI.Label(arrowRect, "▼", CenteredStyle(28, Color.white));
            Rect buttonRect = new Rect((Screen.width - buttonWidth) * 0.5f, arrowRect.yMax + 2f, buttonWidth, buttonHeight);
            GUIStyle buttonStyle = new GUIStyle(GUI.skin.button)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                fontSize = Mathf.RoundToInt(buttonHeight * 0.38f)
            };
            if (GUI.Button(buttonRect, "FULL VERSION", buttonStyle))
            {
                ConfirmTrialPreview();
            }
        }

        private void DrawCelebration()
        {
            DrawDimmer();
            float remaining = Mathf.Clamp01((celebrationUntil - Time.unscaledTime) / CelebrationDuration);
            float progress = 1f - remaining;
            float pulse = 0.94f + Mathf.Sin(progress * Mathf.PI) * 0.10f;
            float badgeSize = Mathf.Clamp(Mathf.Min(Screen.width, Screen.height) * 0.54f * pulse, 240f, 510f);
            Rect badgeRect = new Rect(
                (Screen.width - badgeSize) * 0.5f,
                (Screen.height - badgeSize) * 0.5f,
                badgeSize,
                badgeSize);
            DrawBadge(badgeRect, celebrationLevel, false);
        }

        private void DrawExpanded()
        {
            DrawDimmer();
            float badgeSize = Mathf.Clamp(Mathf.Min(Screen.width, Screen.height) * 0.62f, 270f, 560f);
            Rect badgeRect = new Rect(
                (Screen.width - badgeSize) * 0.5f,
                Mathf.Max(20f, (Screen.height - badgeSize) * 0.43f),
                badgeSize,
                badgeSize);
            bool locked = currentLevel <= 0;
            DrawBadge(badgeRect, locked ? 1 : currentLevel, locked);

            Rect closeRect = new Rect((Screen.width - 180f) * 0.5f, badgeRect.yMax + 12f, 180f, 52f);
            GUIStyle closeStyle = new GUIStyle(GUI.skin.button)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                fontSize = 20
            };
            if (GUI.Button(closeRect, "CLOSE", closeStyle))
            {
                expanded = false;
            }
        }

        private void DrawBadge(Rect rect, int level, bool locked)
        {
            Texture2D texture = TextureFor(level);
            if (texture == null)
            {
                return;
            }

            Color previousColor = GUI.color;
            if (locked)
            {
                GUI.color = new Color(0.38f, 0.38f, 0.38f, 0.92f);
            }

            GUI.DrawTexture(rect, texture, ScaleMode.ScaleToFit, true);
            GUI.color = previousColor;
        }

        private Texture2D TextureFor(int level)
        {
            if (level >= (int)RunloopBadgeLevel.Master)
            {
                return masterTexture;
            }

            if (level >= (int)RunloopBadgeLevel.Certified)
            {
                return certifiedTexture;
            }

            return ownerTexture;
        }

        private static void DrawDimmer()
        {
            Color previousColor = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.78f);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = previousColor;
        }

        private static void DrawLabelBacking(Rect rect)
        {
            Color previousColor = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.68f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previousColor;
        }

        private static GUIStyle CenteredStyle(int size, Color color)
        {
            GUIStyle style = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                fontSize = size
            };
            style.normal.textColor = color;
            return style;
        }
    }
}

