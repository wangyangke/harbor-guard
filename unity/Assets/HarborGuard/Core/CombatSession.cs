using System;
using System.Collections.Generic;

namespace HarborGuard.Core
{
    public enum RoundPhase { Ready, Playing, WaveBreak, Victory, Defeat }

    public readonly struct ShotTicket
    {
        public readonly int Round, Id;
        public ShotTicket(int round, int id) { Round = round; Id = id; }
    }

    public readonly struct EnemyTicket
    {
        public readonly int Round, Wave, Id;
        public EnemyTicket(int round, int wave, int id) { Round = round; Wave = wave; Id = id; }
    }

    /// <summary>Deterministic round rules. Rendering, input, enemies and persistence live outside.</summary>
    public sealed class CombatSession
    {
        public const int MagazineSize = 8;
        public const float ReloadDuration = 1.25f;
        public const float ShotInterval = .19f;
        public const float BreakDuration = 5f;
        public const int IntermissionRecovery = 12;
        public const int PrecisionChargeGoal = 3;
        public int StageCount => CampaignStage.Count;
        public CampaignStage Stage => CampaignStage.Get(Math.Max(1, Wave));
        private readonly HashSet<int> pendingShots = new HashSet<int>();
        private readonly HashSet<int> resolvedEnemies = new HashSet<int>();
        private int generation, shotSerial;
        private float cooldown, reloadRemaining, breakRemaining, queuedFireRemaining;
        public const float FireInputBuffer = .10f;

        public RoundPhase Phase { get; private set; } = RoundPhase.Ready;
        public bool Paused { get; private set; }
        public bool IsPractice { get; private set; }
        public int Wave { get; private set; }
        public int Health { get; private set; } = 100;
        public int Ammo { get; private set; } = MagazineSize;
        public int Score { get; private set; }
        public int Shots { get; private set; }
        public int Hits { get; private set; }
        public int Combo { get; private set; }
        public int BestCombo { get; private set; }
        public int PrecisionChain { get; private set; }
        public int AmmoRefunds { get; private set; }
        public int Kills { get; private set; }
        public int ResolvedThisWave => resolvedEnemies.Count;
        public int EnemiesThisWave => IsPractice ? 3 : Stage.Enemies;
        public int ScoreMultiplier => 1 + Math.Min(Combo / 4, 3);
        public int PrecisionCharge => PrecisionChain % PrecisionChargeGoal;
        public bool OverdriveActive => Combo >= 4;
        public bool Reloading => reloadRemaining > 0;
        public float ReloadProgress => Reloading ? 1 - reloadRemaining / ReloadDuration : 0;
        public float BreakRemaining => breakRemaining;
        public float Elapsed { get; private set; }
        public float Accuracy => Shots == 0 ? 0 : Hits * 100f / Shots;
        public int MissionStars => MissionRating.Stars(Phase,IsPractice,Health,Accuracy);
        public bool Active => Phase == RoundPhase.Playing && !Paused;
        public bool Finished => Phase == RoundPhase.Victory || Phase == RoundPhase.Defeat;

        public void Start(bool practice = false)
        {
            IsPractice = practice;
            generation++; shotSerial = 0;
            pendingShots.Clear(); resolvedEnemies.Clear();
            Phase = RoundPhase.Playing; Paused = false; Wave = 1;
            Health = 100; Ammo = MagazineSize; Score = Shots = Hits = Combo = BestCombo = PrecisionChain = AmmoRefunds = Kills = 0;
            cooldown = reloadRemaining = breakRemaining = queuedFireRemaining = Elapsed = 0;
        }

        public void Tick(float delta)
        {
            if (Paused || delta <= 0 || float.IsNaN(delta) || float.IsInfinity(delta)) return;
            if (Phase == RoundPhase.Playing)
            {
                Elapsed += delta;
                queuedFireRemaining = Math.Max(0, queuedFireRemaining - delta);
                cooldown = Math.Max(0, cooldown - delta);
                if (Reloading)
                {
                    reloadRemaining = Math.Max(0, reloadRemaining - delta);
                    if (!Reloading) Ammo = MagazineSize;
                }
            }
            else if (Phase == RoundPhase.WaveBreak)
            {
                breakRemaining = Math.Max(0, breakRemaining - delta);
                if (breakRemaining == 0)
                {
                    Wave++; resolvedEnemies.Clear(); pendingShots.Clear();
                    cooldown = reloadRemaining = 0;
                    Ammo = MagazineSize; Phase = RoundPhase.Playing;
                }
            }
        }

        // Preserve one fresh press near the end of cooldown, never the held state.
        public bool QueueFire()
        {
            if(!Active||Reloading||Ammo==0||cooldown>FireInputBuffer||queuedFireRemaining>0)return false;
            queuedFireRemaining=FireInputBuffer;return true;
        }
        public void CancelQueuedFire() => queuedFireRemaining=0;
        public bool TryFireQueued(out ShotTicket ticket)
        {
            ticket=default;
            if(queuedFireRemaining<=0)return false;
            if(!TryFire(out ticket))return false;
            CancelQueuedFire();return true;
        }

        public bool TryFire(out ShotTicket ticket)
        {
            ticket = default;
            if (!Active || Reloading || Ammo == 0 || cooldown > 0) return false;
            Ammo--; Shots++; cooldown = ShotInterval;
            int id = ++shotSerial;
            pendingShots.Add(id); ticket = new ShotTicket(generation, id);
            return true;
        }

        // Resolve each ray exactly once, including misses. Old round results are harmless.
        public bool ResolveShot(ShotTicket ticket, bool hit, bool precision = false)
        {
            if (ticket.Round != generation || !pendingShots.Remove(ticket.Id) || !Active) return false;
            if (!hit) { Combo = PrecisionChain = 0; return true; }
            Hits++; Combo++; BestCombo = Math.Max(BestCombo, Combo);
            if (precision)
            {
                PrecisionChain++;
                if(PrecisionChain%PrecisionChargeGoal==0&&Ammo<MagazineSize){Ammo++;AmmoRefunds++;}
            }
            else PrecisionChain=0;
            if (!IsPractice) Score += (precision ? 150 : 100) * ScoreMultiplier;
            return true;
        }

        public EnemyTicket CreateEnemyTicket(int id) => new EnemyTicket(generation, Wave, id);
        private bool AcceptEnemy(EnemyTicket enemy) => Active && enemy.Round == generation &&
            enemy.Wave == Wave && enemy.Id >= 0 && enemy.Id < EnemiesThisWave && resolvedEnemies.Add(enemy.Id);

        public void EnemyDefeated(EnemyTicket enemy)
        {
            if (!AcceptEnemy(enemy)) return;
            Kills++;
            CheckWave();
        }

        public void EnemyEscaped(EnemyTicket enemy)
        {
            if (IsPractice) return;
            if (!AcceptEnemy(enemy)) return;
            Health = Math.Max(0, Health - 18); Combo = PrecisionChain = 0;
            if (Health == 0) Finish(RoundPhase.Defeat);
            else CheckWave();
        }

        // A living monster can attack again; attacks never resolve or remove it from the wave.
        public bool EnemyAttack(EnemyTicket enemy)
        {
            if(IsPractice||!Active||enemy.Round!=generation||enemy.Wave!=Wave||
                enemy.Id<0||enemy.Id>=EnemiesThisWave||resolvedEnemies.Contains(enemy.Id))return false;
            Health=Math.Max(0,Health-12);Combo=PrecisionChain=0;
            if(Health==0)Finish(RoundPhase.Defeat);
            return true;
        }

        public bool Reload()
        {
            if (!Active || Reloading || Ammo == MagazineSize) return false;
            CancelQueuedFire();
            reloadRemaining = ReloadDuration;
            return true;
        }

        public void SetPaused(bool paused)
        {
            if (Phase != RoundPhase.Playing && Phase != RoundPhase.WaveBreak) return;
            Paused = paused;
            CancelQueuedFire();
            pendingShots.Clear();
        }

        private void CheckWave()
        {
            if (resolvedEnemies.Count < EnemiesThisWave) return;
            if (IsPractice || Wave == StageCount) Finish(RoundPhase.Victory);
            else
            {
                CancelQueuedFire();
                Phase = RoundPhase.WaveBreak;
                Health = Math.Min(100, Health + IntermissionRecovery);
                pendingShots.Clear(); breakRemaining = BreakDuration; reloadRemaining = 0;
            }
        }

        private void Finish(RoundPhase phase)
        {
            CancelQueuedFire();
            Phase = phase; Paused = false; pendingShots.Clear(); reloadRemaining = 0;
        }
    }
}
