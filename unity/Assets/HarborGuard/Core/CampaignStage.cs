using System;

namespace HarborGuard.Core
{
    /// <summary>One campaign contract shared by spawning, scenery and HUD. No Unity dependencies.</summary>
    public sealed class CampaignStage
    {
        public readonly string Name, Brief;
        public readonly int Enemies, MaxActive, SlotCount, ArmorEvery, EliteType, EliteIndex;
        public readonly float SpawnInterval, AttackScale;
        private CampaignStage(string name,string brief,int enemies,int active,int slots,float interval,float attack,int armorEvery,
            int eliteType=0,int eliteIndex=-1)
        {Name=name;Brief=brief;Enemies=enemies;MaxActive=active;SlotCount=slots;SpawnInterval=interval;AttackScale=attack;
         ArmorEvery=armorEvery;EliteType=eliteType;EliteIndex=eliteIndex;}
        private static readonly CampaignStage[] stages={
            new CampaignStage("晨雾码头","单路逼近 · 熟悉连续命中",5,1,4,2f,1.18f,0),
            new CampaignStage("双栈桥警戒","双路逼近 · 石像鬼首次出现",7,2,8,1.8f,1.10f,4),
            new CampaignStage("货柜区增援","远端增援 · 留意靠近防线的敌人",9,2,12,1.6f,1.02f,3),
            new CampaignStage("落日航道","三目标交替 · 优先处理飞行蝙蝠",11,3,12,1.45f,.95f,3),
            new CampaignStage("红港封锁","重甲增援 · 精准命中节省弹药",13,3,12,1.3f,.88f,2),
            new CampaignStage("暮色警报","攻击加快 · 换弹时留意新目标",15,3,12,1.15f,.82f,2),
            new CampaignStage("蓝夜守望","四目标并发 · 废钢巨汉登场",17,4,12,1f,.76f,2,5,8),
            new CampaignStage("零号码头决战","最后增援 · 潮汐恐魔此刻上岸",20,4,12,.85f,.72f,2,6,10)
        };
        public static int Count => stages.Length;
        public static CampaignStage Get(int wave)
        {
            if(wave<1||wave>Count)throw new ArgumentOutOfRangeException(nameof(wave));
            return stages[wave-1];
        }
        public static bool FinalBoss(int wave,int enemyIndex)
        {
            if(wave<1||wave>Count)return false;
            return wave==Count&&enemyIndex==stages[Count-1].Enemies-1;
        }
        public bool IsElite(int index) => EliteType>0&&index==EliteIndex;
        public int EnemyType(int index)
        {
            // Named elites get their slot before the armour cadence, otherwise a stage's
            // armoured beat would quietly swallow the one spawn that matters.
            if(IsElite(index))return EliteType;
            if(ArmorEvery>0&&(index+1)%ArmorEvery==0)return 1;
            // Sea-fog wraiths only join the three largest late waves.
            if(Enemies>=15&&index%5==2)return 4;
            return index%3==1?0:2;
        }
    }
}
