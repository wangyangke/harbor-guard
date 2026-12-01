namespace HarborGuard.Core
{
    /// <summary>Stable campaign rating contract shared by runtime UI and tests.</summary>
    public static class MissionRating
    {
        public static int Stars(RoundPhase phase,bool practice,int health,float accuracy)
        {
            if(practice||phase!=RoundPhase.Victory)return 0;
            int stars=1;
            if(health>=70)stars++;
            if(accuracy>=60)stars++;
            return stars;
        }

        public static string Label(int stars)
        {
            switch(stars)
            {
                case 3:return "王牌守卫";
                case 2:return "稳固防线";
                case 1:return "完成守卫";
                default:return "继续作战";
            }
        }
    }
}
