using UnityEngine;

namespace VanCan
{
    public sealed partial class FishingGame
    {
        private float castClock;
        private int recentDamage;
        private float lastFishHit = -10;
        private GUIStyle damageNumber;
        private static readonly string[] TechniqueNames = { "Giật mạnh", "Hãm cá", "Xả cước" };
        private float damageStarted = -10;

        private void DrawCastMeter()
        {
            bool canCast = FishingRules.CanCast(player, mapIndex, farCast);
            string caption = aimingCast ? "Ném mồi" : "Quăng cần";
            if (!canCast) caption = "Thiếu thể lực";

            int meters = 0;
            bool perfect = false;
            if (aimingCast)
            {
                float timing = Mathf.PingPong((Time.unscaledTime - castClock) * 1.4f, 1);
                perfect = FishingRules.IsPerfectCast(timing);
                meters = FishingRules.CastDistance(player, mapIndex, farCast, timing);
                Frame(new Rect(424, 690, 680, 123), 20, Panel);
                Text(new Rect(450, 701, 622, 42), $"{(perfect ? "Đúng lực · Tăng cơ hội cá to" : "Canh vùng vàng để gặp cá to")}  ·  {meters} m", body, perfect ? Gold : White);
                var meter = new Rect(450, 759, 622, 22);
                for (int band = 0; band < 21; band++)
                {
                    float quality = 1 - Mathf.Abs(band - 10) / 10f;
                    Fill(new Rect(meter.x + band * meter.width / 21, meter.y, meter.width / 21 + 1, meter.height),
                        Color.Lerp(Red, Accent, quality));
                }
                float goldHalf = meter.width * (float)FishingRules.PerfectCastHalfWidth;
                Fill(new Rect(meter.center.x - goldHalf, meter.y, goldHalf * 2, meter.height), Gold);
                Fill(new Rect(meter.x + meter.width * timing - 4, meter.y - 6, 8, meter.height + 12), White, 3);
                if (Action(new Rect(967, 645, 137, 40), "Hủy ngắm", PanelLight))
                    aimingCast = false;
            }

            if (!RoundAction(MainFishingAction, caption, Accent, canCast)) return;
            if (!aimingCast)
            {
                aimingCast = true;
                castClock = Time.unscaledTime;
                return;
            }
            aimingCast = false;
            levelAtCast = FishingRules.LevelForXp(player.Xp);
            round = FishingRules.Start(player, mapIndex, farCast, random, meters, perfect);
            if (round == null)
            {
                Notice("Không thể quăng cần. Kiểm tra thể lực và tầm cần.");
                return;
            }

            lastPhase = round.Phase;
            damageStarted = lastFishHit = -10;
            SavePlayer(perfect ? (System.Action)(() => Notice("Quăng đúng lực · Tăng cơ hội cá to")) : null,
                "Chưa lưu được lượt câu");
        }

        private void DrawFightStatus()
        {
            Frame(new Rect(409, 116, 782, 127), 18, Panel);
            Text(new Rect(429, 123, 742, 36),
                $"Sức cá {Mathf.CeilToInt((float)round.Health)}/{round.Fish.Hp}  ·  {Mathf.CeilToInt((float)round.TimeLeft)} giây",
                center);
            Color healthColor = ColorHex(0xE84636);
            if (Time.unscaledTime - lastFishHit < .12f) healthColor = ColorHex(0xFF8C5F);
            Bar(new Rect(442, 169, 716, 18), (float)(round.Health / round.Fish.Hp), healthColor);
            string direction = round.RequiredDirection < 0 ? "Kéo trái" : round.RequiredDirection > 0 ? "Kéo phải" : round.FishSurging ? "Cá đang vùng vẫy" : "Giữ kéo dây";
            if (round.Tension >= 80) direction = "Dây sắp đứt · Nhả tay";
            Text(new Rect(432, 192, 736, 36),
                direction,
                center, round.Tension >= 80 ? Red : Gold);

            Vector2[] slots = SkillPositions;
            for (int skill = 0; skill < TechniqueNames.Length && round.TimedCast; skill++)
                if (RoundAction(new Rect(slots[skill].x, slots[skill].y, 103, 103),
                    TechniqueNames[skill], SkillColors[skill], round.CanUseTechnique(skill)))
                    UseTechnique(skill);
            if (round.SkillAvailable && RoundAction(new Rect(1303, 738, 86, 86), "Giữ dây", Gold))
                UseSkill();

            float elapsed = Time.unscaledTime - damageStarted;
            if (Time.unscaledTime - lastFishHit >= .9f || recentDamage <= 0 ||
                !world.TryGetFloatScreenPosition(out Vector2 position)) return;

            damageNumber ??= Style(48, FontStyle.Bold, TextAnchor.MiddleCenter);
            Vector2 anchor = ToHud(position);
            float x = Mathf.Clamp(anchor.x, 105, 1495);
            float y = Mathf.Clamp(anchor.y - 72 - Mathf.Min(elapsed, .9f) * 45, 276, 678);
            var popup = new Rect(x - 90, y - 29, 180, 65);
            Frame(popup, 24, ColorHex(0x551B1A), ColorHex(0xFF9B6D));
            Text(popup, $"−{recentDamage}", damageNumber, ColorHex(0xFFE5C0));
        }

        private void RecordDamage(int previousHealth)
        {
            int lost = previousHealth - Mathf.CeilToInt((float)round.Health);
            if (lost <= 0) return;

            float now = Time.unscaledTime;
            lastFishHit = now;
            if (now - damageStarted > .48f)
            {
                damageStarted = now;
                recentDamage = 0;
            }
            recentDamage += lost;
        }

        private void PullSide(int direction)
        {
            if (round.RequiredDirection == 0) return;
            int before = Mathf.CeilToInt((float)round.Health);
            bool correct = round.CounterPull(direction);
            RecordDamage(before);
            Notice(correct ? "Đúng hướng" : "Sai hướng · dây căng hơn");
            if (round.IsFinished) CompleteRound();
            else SavePlayer();
        }

        private void UseTechnique(int skill)
        {
            int before = Mathf.CeilToInt((float)round.Health);
            if (!round.UseTechnique(skill)) return;
            RecordDamage(before);
            if (round.IsFinished) CompleteRound();
            else SavePlayer(failureTitle: "Chưa lưu được kỹ năng");
        }
    }
}
