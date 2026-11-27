using UnityEngine;

namespace VanCan
{
    public sealed partial class FishingGame
    {
        private float castClock;
        private int recentDamage;
        private static readonly string[] TechniqueNames = { "Giật mạnh", "Hãm cá", "Xả cước" };
        private float damageStarted = -10;

        private void DrawCastMeter()
        {
            Frame(new Rect(48, 700, 1504, 132), 22, new Color(.023f, .069f, .092f, .93f));
            float timing = Mathf.PingPong((Time.unscaledTime - castClock) * 1.4f, 1);
            int meters = FishingRules.CastDistance(player, mapIndex, farCast, timing);
            Text(new Rect(80, 707, 1020, 43),
                $"Canh giữa để quăng xa  ·  {meters} m  ·  {FishingRules.EnergyPerCast} thể lực", body);
            var meter = new Rect(80, 768, 1015, 28);
            for (int band = 0; band < 21; band++)
            {
                float quality = 1 - Mathf.Abs(band - 10) / 10f;
                Fill(new Rect(meter.x + band * meter.width / 21, meter.y, meter.width / 21 + 1, meter.height),
                    Color.Lerp(Red, Accent, quality));
            }

            Fill(new Rect(meter.center.x - 35, meter.y, 70, meter.height), Gold);
            Fill(new Rect(meter.x + meter.width * timing - 4, meter.y - 6, 8, meter.height + 12), White, 3);
            string castLabel = player.Energy >= FishingRules.EnergyPerCast ? "Quăng cần" : "Thiếu thể lực";
            if (!Action(new Rect(1188, 731, 330, 65), castLabel, Accent,
                FishingRules.CanCast(player, mapIndex, farCast))) return;

            levelAtCast = FishingRules.LevelForXp(player.Xp);
            round = FishingRules.Start(player, mapIndex, farCast, random, meters);
            if (round == null)
            {
                Notice("Không thể quăng cần. Kiểm tra thể lực và tầm cần.");
                return;
            }

            lastPhase = round.Phase;
            damageStarted = -10;
            SavePlayer(failureTitle: "Chưa lưu được lượt câu");
        }

        private void DrawFightStatus()
        {
            Frame(new Rect(409, 116, 782, 127), 18, Panel);
            Text(new Rect(429, 123, 742, 36),
                $"Sức cá {Mathf.CeilToInt((float)round.Health)}/{round.Fish.Hp}  ·  {Mathf.CeilToInt((float)round.TimeLeft)} giây",
                center);
            Bar(new Rect(442, 169, 716, 18), (float)(round.Health / round.Fish.Hp), Red);
            string direction = round.RequiredDirection < 0 ? "Kéo trái" : round.RequiredDirection > 0 ? "Kéo phải" : "Giữ kéo dây";
            Text(new Rect(432, 192, 736, 36),
                $"{direction}{(round.TimedCast ? $"  ·  Đổi hướng {round.TurnsCompleted}/3" : "")}  ·  Lực kéo {round.PullStrength} / Lực cá {round.FishStrength}",
                center, Gold);

            for (int skill = 0; skill < TechniqueNames.Length && round.TimedCast; skill++)
                if (Action(new Rect(985 + skill * 188, 630, 174, 51), TechniqueNames[skill], PanelLight, round.CanUseTechnique(skill)))
                    UseTechnique(skill);
            if (Action(new Rect(959, 731, 164, 65), "Giữ dây", PanelLight, round.SkillAvailable))
                UseSkill();

            float elapsed = Time.unscaledTime - damageStarted;
            if (elapsed < .65f && recentDamage > 0 && world.TryGetFloatScreenPosition(out Vector2 position))
            {
                Vector3 guiPosition = GUI.matrix.inverse.MultiplyPoint3x4(new Vector3(position.x, Screen.height - position.y, 0));
                float x = guiPosition.x;
                float y = guiPosition.y;
                Text(new Rect(x - 65, y - 65 - elapsed * 55, 130, 49), $"−{recentDamage}", center, Red);
            }
        }

        private void RecordDamage(int previousHealth)
        {
            int lost = previousHealth - Mathf.CeilToInt((float)round.Health);
            if (lost <= 0) return;

            float now = Time.unscaledTime;
            if (now - damageStarted > .42f)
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
