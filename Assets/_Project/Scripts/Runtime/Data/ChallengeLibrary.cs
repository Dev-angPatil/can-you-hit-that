using System.Collections.Generic;
using System.Linq;
using CanYouHitThat.Core;
using UnityEngine;

namespace CanYouHitThat.Data
{
    /// <summary>
    /// Loads challenges from Resources/Challenges (ordered by <see cref="ChallengeDefinition.order"/>).
    /// Falls back to built-in placeholder flicks so the game runs with zero assets.
    /// </summary>
    public static class ChallengeLibrary
    {
        public const string ResourcesFolder = "Challenges";

        public static List<ChallengeDefinition> Load()
        {
            var assets = Resources.LoadAll<ChallengeDefinition>(ResourcesFolder);
            if (assets != null && assets.Length > 0)
                return assets.OrderBy(c => c.order).ToList();
            return CreateDefaults();
        }

        /// <summary>
        /// PLACEHOLDER values: replace with numbers measured from the six reference clips
        /// (start view, flick angle, distance, pro time-to-shot).
        /// </summary>
        public static List<ChallengeDefinition> CreateDefaults()
        {
            return new List<ChallengeDefinition>
            {
                Make(1, "Door Swing (demo set)", WeaponKind.Rifle, false, yaw: 36.71f, pitch: 0f, dist: 18.4f,
                     pro: 0.32f, max: 1.3f, difficulty: 3, note: "Demo location: enemy swings out of the right doorway.",
                     env: "demo-courtyard"),
                Make(2, "Pistol Snap", WeaponKind.Pistol, false, yaw: -40f, pitch: 3f, dist: 15f,
                     pro: 0.32f, max: 1.2f, difficulty: 3, note: "Mid-range one-tap to the left."),
                Make(3, "Over-the-Shoulder", WeaponKind.Rifle, false, yaw: 65f, pitch: -2f, dist: 18f,
                     pro: 0.38f, max: 1.4f, difficulty: 3, note: "Wide hip-fire flick to the right."),
                Make(4, "Long Angle Pick", WeaponKind.Marksman, true, yaw: -12f, pitch: 1.5f, dist: 40f,
                     pro: 0.30f, max: 1.2f, difficulty: 2, note: "Small precise ADS adjustment at range."),
                Make(5, "Strafe Read", WeaponKind.Rifle, false, yaw: 20f, pitch: 0f, dist: 20f,
                     pro: 0.35f, max: 1.4f, difficulty: 4, note: "Target is strafing.", strafe: 5.4f, strafeDist: 3f),
                Make(6, "The Big One", WeaponKind.Sniper, true, yaw: -75f, pitch: 0.5f, dist: 25f,
                     pro: 0.45f, max: 1.6f, difficulty: 5, note: "Huge scoped flick behind the left shoulder."),
            };
        }

        static ChallengeDefinition Make(int order, string title, WeaponKind weapon, bool scoped,
            float yaw, float pitch, float dist, float pro, float max, int difficulty, string note,
            float strafe = 0f, float strafeDist = 0f, string env = "range")
        {
            var c = ScriptableObject.CreateInstance<ChallengeDefinition>();
            c.name = $"Challenge{order:00}_{title.Replace(" ", "")}";
            c.order = order;
            c.title = title;
            c.reference = note;
            c.difficulty = difficulty;
            c.weapon = weapon;
            c.startScoped = scoped;
            c.targetYawOffset = yaw;
            c.targetPitchOffset = pitch;
            c.targetDistance = dist;
            c.proTime = pro;
            c.maxTime = max;
            c.strafeSpeed = strafe;
            c.strafeDistance = strafeDist;
            c.environmentId = env;
            return c;
        }
    }
}
