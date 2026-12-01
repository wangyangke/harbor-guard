using System;
using HarborGuard.Core;
using UnityEngine;
using UnityEngine.UI;

namespace HarborGuard
{
    public sealed class HarborHud : MonoBehaviour
    {
        private Font font;
        private Transform anchor, view;
        private bool menuWasVisible;
        private GameObject menu;
        private GameObject statusHud;
        private GameObject stageBanner;
        private CanvasGroup stageBannerGroup;
        private GameObject eliteAlert;
        private CanvasGroup eliteAlertGroup;
        private Text eliteAlertText;
        private Text eliteTag;
        private float eliteRemaining;
        private Text stats, status, subtitle, result, footer, title, buttonText, reloadText, practiceText, hitText,stageNumber,stageName,stageBrief;
        private HarborButton mainButton, restartButton, practiceButton;
        private Image damage, reloadBar;
        private readonly Image[] chargePips=new Image[CombatSession.PrecisionChargeGoal];
        private float damageAlpha;
        private float hitRemaining;
        private float stageRemaining;
        private HarborEnemy aimTarget;
        private HarborEnemy threatTarget;
        private float threatDistance=float.PositiveInfinity;
        private bool aimPrecision;
        public void SetAim(HarborEnemy target,bool precision){aimTarget=target;aimPrecision=precision;}
        public void SetThreat(HarborEnemy target,float distance){threatTarget=target;threatDistance=distance;}
        private Action start, resume, restart;
        private readonly Color cream = new Color(.94f,.94f,.85f);
        private readonly Color muted = new Color(.62f,.76f,.78f);
        // Victory medal anchors right in front of the player (0.82m) for physical MR proximity
        private static readonly Vector3 MedalAnchor = new Vector3(0f,.12f,.82f);
        private Transform medal;
        private Material medalMaterial;
        private Light medalLight;
        private int medalStars = -1;
        private float medalClock;
        private Quaternion medalFace = Quaternion.identity;
        public bool MenuVisible => menu != null && menu.activeSelf;
        public bool MedalVisible => medal != null && medal.gameObject.activeSelf;
        public int MedalStars => medalStars;
        public bool EliteAlertVisible => eliteAlert != null && eliteAlert.activeSelf;
        public string EliteAlertText => eliteAlertText != null ? eliteAlertText.text : "";

        public void Build(Transform viewAnchor,Action onStart,Action onResume,Action onRestart,Action onReload,Action onPause,Action onPractice)
        {
            view=viewAnchor;
            anchor=new GameObject("Station UI anchor").transform;anchor.SetParent(transform,false);
            PlaceStation();start=onStart;resume=onResume;restart=onRestart;
            font=Resources.Load<Font>("Fonts/NotoSansSC-Regular");
            if(font==null)font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var hud=Canvas("HUD",new Vector2(1200,210),new Vector3(0,.57f,2.25f),.00145f);
            statusHud=hud.gameObject;
            Panel(hud,"Status shadow",new Vector2(0,-8),new Vector2(1220,188),new Color(0,0,0,.34f));
            Panel(hud,"Status strip",new Vector2(0,0),new Vector2(1200,180),new Color(.018f,.055f,.085f,.93f));
            Panel(hud,"Status accent",new Vector2(-596,0),new Vector2(8,180),new Color(1,.35f,.10f));
            Label(hud,"HARBOR / 08",new Vector2(-470,50),new Vector2(235,60),30,new Color(1,.65f,.28f));
            stats=Label(hud,"",new Vector2(90,50),new Vector2(860,60),33,cream);
            Label(hud,"精准",new Vector2(-535,-23),new Vector2(86,50),21,new Color(1,.65f,.28f));
            for(int i=0;i<chargePips.Length;i++)
                chargePips[i]=Panel(hud,"Precision charge "+(i+1),new Vector2(-458+i*24,-23),new Vector2(15,28),new Color(.10f,.20f,.24f));
            status=Label(hud,"",new Vector2(-75,-23),new Vector2(570,58),25,muted);
            var pause=Button(hud,"暂停",new Vector2(465,-22),new Vector2(155,58),onPause);
            var reloadButton=Button(hud,"换弹",new Vector2(280,-22),new Vector2(155,58),onReload);
            reloadText=reloadButton.GetComponentInChildren<Text>();
            var progress=Panel(hud,"Reload track",new Vector2(-180,-69),new Vector2(800,5),new Color(.15f,.24f,.29f));
            reloadBar=Panel(progress.transform,"Reload fill",Vector2.zero,new Vector2(800,5),new Color(.95f,.67f,.27f));
            reloadBar.rectTransform.pivot=new Vector2(0,.5f);reloadBar.rectTransform.anchoredPosition=new Vector2(-400,0);

            var stage=Canvas("Stage arrival",new Vector2(820,210),new Vector3(0,.03f,2.12f),.00135f);
            stageBanner=stage.gameObject;stageBannerGroup=stageBanner.AddComponent<CanvasGroup>();
            Panel(stage,"Stage shadow",new Vector2(0,-8),new Vector2(830,202),new Color(0,0,0,.34f));
            Panel(stage,"Stage panel",Vector2.zero,new Vector2(820,190),new Color(.012f,.045f,.075f,.92f));
            Panel(stage,"Stage signal",new Vector2(-406,0),new Vector2(8,190),new Color(1,.32f,.08f));
            stageNumber=Label(stage,"",new Vector2(-300,38),new Vector2(180,48),23,new Color(1,.65f,.28f));
            stageName=Label(stage,"",new Vector2(45,35),new Vector2(520,62),40,cream,TextAnchor.MiddleLeft);
            stageBrief=Label(stage,"",new Vector2(0,-42),new Vector2(720,52),24,muted,TextAnchor.MiddleCenter);
            stageBanner.SetActive(false);

            // Late stages field a single named elite; a short strip fires the moment it lands
            // so the spawn is not just a tougher silhouette in the crowd.
            var elite=Canvas("Elite arrival",new Vector2(640,110),new Vector3(0,.30f,2.15f),.0014f);
            eliteAlert=elite.gameObject;eliteAlertGroup=eliteAlert.AddComponent<CanvasGroup>();
            Panel(elite,"Elite shadow",new Vector2(0,-6),new Vector2(648,118),new Color(0,0,0,.32f));
            Panel(elite,"Elite strip",Vector2.zero,new Vector2(640,110),new Color(.17f,.035f,.02f,.94f));
            Panel(elite,"Elite signal",new Vector2(-314,0),new Vector2(8,110),new Color(1,.30f,.10f));
            eliteTag=Label(elite,"精英出现",new Vector2(-200,0),new Vector2(150,60),24,new Color(1,.55f,.22f));
            eliteAlertText=Label(elite,"",new Vector2(70,0),new Vector2(400,62),32,cream,TextAnchor.MiddleLeft);
            eliteAlert.SetActive(false);

            var canvas=Canvas("Briefing & result",new Vector2(1180,820),new Vector3(0,-.02f,2.3f),.00142f);
            menu=canvas.gameObject;
            Panel(canvas,"Menu shadow",new Vector2(0,-12),new Vector2(1200,840),new Color(0,0,0,.42f));
            Panel(canvas,"Menu backdrop",Vector2.zero,new Vector2(1180,820),new Color(.012f,.045f,.075f,.95f));
            Panel(canvas,"Signal header",new Vector2(0,405),new Vector2(1180,10),new Color(1,.36f,.10f));
            Panel(canvas,"Signal footer",new Vector2(0,-405),new Vector2(1180,5),new Color(.1f,.85f,.82f));
            Label(canvas,"H A R B O R   G U A R D",new Vector2(0,315),new Vector2(1000,55),25,new Color(1,.65f,.28f),TextAnchor.MiddleCenter);
            title=Label(canvas,"码头守卫",new Vector2(0,211),new Vector2(1000,130),76,cream,TextAnchor.MiddleCenter);
            subtitle=Label(canvas,"守住零号码头，阻止怪物突破防线",new Vector2(0,116),new Vector2(1050,70),31,muted,TextAnchor.MiddleCenter);
            result=Label(canvas,"",new Vector2(0,-5),new Vector2(1040,150),29,cream,TextAnchor.MiddleCenter);
            mainButton=Button(canvas,"开始战斗",new Vector2(-185,-178),new Vector2(350,94),()=>start());
            mainButton.NormalColor=new Color(.90f,.25f,.075f,.98f);
            mainButton.HoverColor=new Color(1f,.48f,.16f,1f);mainButton.Hover(false);
            buttonText=mainButton.GetComponentInChildren<Text>();
            restartButton=Button(canvas,"重新开始",new Vector2(205,-178),new Vector2(350,94),()=>restart());
            practiceButton=Button(canvas,"练习瞄准",new Vector2(205,-178),new Vector2(350,94),onPractice);
            practiceText=practiceButton.GetComponentInChildren<Text>();
            footer=Label(canvas,"",new Vector2(0,-300),new Vector2(1060,140),23,muted,TextAnchor.MiddleCenter);
            var confirmation=Canvas("Shot confirmation",new Vector2(1000,100),new Vector3(0,-.29f,2.1f),.0014f,true);
            hitText=Label(confirmation,"",Vector2.zero,new Vector2(1000,100),40,cream,TextAnchor.MiddleCenter);
            var flash=Canvas("Damage feedback",new Vector2(1000,650),new Vector3(0,0,1.7f),.0017f,true);
            damage=Panel(flash,"Hit feedback",Vector2.zero,new Vector2(1000,650),new Color(.7f,.08f,.04f,0));
            damage.raycastTarget=false;
        }
        public void UpdateView(CombatSession session,string scheme,int best,int bestStars,float bestAccuracy,int victories,float delta,bool handsMode=false,string inputHint="",bool inputReady=true)
        {
            Set(stats,session.IsPractice?$"瞄准练习  {session.Kills} / 3     无伤模式     弹药 {session.Ammo:00} / 08":
                $"第 {Mathf.Max(1,session.Wave)} / {session.StageCount} 关     生命 {session.Health}     弹药 {session.Ammo:00} / 08     {session.Score:00000} 分");
            string message=session.Reloading?"正在换弹…":session.Ammo==0?"弹匣空了 · 点击换弹或按 R":
                session.IsPractice?"圆形准星显示落点：金色身体、橙色头部；连续单发击败目标":
                session.Phase==RoundPhase.WaveBreak?$"下一关：{CampaignStage.Get(Mathf.Min(session.Wave+1,session.StageCount)).Name} · 补给 +12 生命 · {Mathf.CeilToInt(session.BreakRemaining)} 秒":
                session.Combo>=2?$"连击 ×{session.Combo} · 得分 {session.ScoreMultiplier} 倍 · 本波 {session.ResolvedThisWave}/{session.EnemiesThisWave}":
                $"{session.Stage.Name} · {session.ResolvedThisWave}/{session.EnemiesThisWave} · 近敌优先";
            if(session.Active&&aimTarget!=null&&aimTarget.Alive)message=$"{aimTarget.CreatureName} · 生命 {aimTarget.Health} · {(aimPrecision?"头部 ×2":"身体 ×1")}";
            else if(session.Active&&threatTarget!=null&&threatTarget.Alive&&threatDistance<=3.2f)
                message=$"防线警报 · {threatTarget.CreatureName}仅剩 {threatDistance:0.0} 米 · 优先击破红色标记";
            if(session.Active&&session.OverdriveActive)message="火力超载 · 每发额外伤害 +1 · 保持命中延续增幅";
            Set(status,handsMode&&!inputReady&&!string.IsNullOrEmpty(inputHint)?inputHint:message);Set(reloadText,session.Reloading?"换弹中…":"换弹");
            for(int i=0;i<chargePips.Length;i++)chargePips[i].color=i<session.PrecisionCharge?new Color(1,.38f,.08f):new Color(.10f,.20f,.24f);
            reloadBar.rectTransform.sizeDelta=new Vector2(800*session.ReloadProgress,5);
            bool show=session.Phase==RoundPhase.Ready||session.Paused||session.Finished;
            if(show&&!menuWasVisible)PlaceStation();
            menuWasVisible=show;
            menu.SetActive(show);
            statusHud.SetActive(!show);
            if(show)
            {
                bool ready=session.Phase==RoundPhase.Ready;
                bool practiced=session.IsPractice&&session.Finished;
                Set(title,ready?"码头守卫":session.Paused?"战术暂停":practiced?"练习完成！":session.Phase==RoundPhase.Victory?"港区守住了！":"防线失守");
                Set(subtitle,ready?"先完成瞄准练习，或直接开始八关港区战役":session.Paused?"当前进度已保存，准备好后继续":practiced?"你已经掌握瞄准与开火，准备正式出发":"重新部署，守住下一次进攻");
                Set(result,ready?(handsMode?$"眼睛看向目标，食指与拇指捏合开火\n红色菱形锁定最危险目标，连续爆头补充弹药\n历史 {Stars(bestStars)} · 最高 {best:00000} 分 · 守住 {victories} 次":$"瞄准移动怪物的头部，优先攻击红色菱形目标\n连续 3 次爆头返还 1 发，4 连击进入火力超载\n历史 {Stars(bestStars)} · 最高 {best:00000} 分 · 最佳命中 {bestAccuracy:0}%"):
                    practiced?$"已完成 3 个目标\n命中率  {session.Accuracy:0}%\n正式挑战中优先处理靠近青色防线的敌人":
                    $"战役评价  {Stars(session.MissionStars)}  {MissionRating.Label(session.MissionStars)}{resultMedalSuffix(session.MissionStars)}\n得分  {session.Score:00000}       最高  {best:00000}\n命中率  {session.Accuracy:0}%       最佳连击  ×{session.BestCombo}\n关卡  {session.Wave}/{session.StageCount} · 击败  {session.Kills}       用时  {session.Elapsed:0} 秒");
                Set(buttonText,ready||practiced?"开始战斗":session.Paused?"继续战斗":"再来一次");
                mainButton.Click=ready||practiced?start:session.Paused?resume:restart;
                restartButton.gameObject.SetActive(session.Paused);
                practiceButton.gameObject.SetActive(ready||practiced);
                Set(practiceText,practiced?"再练一次":"练习瞄准");
                mainButton.GetComponent<RectTransform>().anchoredPosition=new Vector2(session.Paused||ready||practiced?-185:0,-178);
                Set(footer,handsMode?scheme+"\n"+inputHint:scheme+"\n光标对准按钮后点击即可 · 重新连接输入后需松开再按");
            }
            damageAlpha=Mathf.Max(0,damageAlpha-delta*1.4f);
            damage.color=new Color(.75f,.12f,.06f,damageAlpha);
            hitRemaining=Mathf.Max(0,hitRemaining-delta);
            hitText.gameObject.SetActive(!show&&hitRemaining>0);
            hitText.color=new Color(1,.83f,.42f,Mathf.Clamp01(hitRemaining*3));
            UpdateStageBanner(delta,show);
            UpdateEliteAlert(delta,show);
            bool medalWanted=!session.IsPractice&&session.Phase==RoundPhase.Victory;
            UpdateMedal(delta,medalWanted,medalWanted?session.MissionStars:0);
        }
        // The generated medal is the only physical reward in the loop, so it floats above
        // the result card, swings instead of spinning, and is graded by the stars earned.
        private void UpdateMedal(float delta,bool wanted,int stars)
        {
            if(!wanted)
            {
                if(medal!=null&&medal.gameObject.activeSelf)medal.gameObject.SetActive(false);
                medalStars=-1;return;
            }
            if(medal==null)BuildMedal();
            if(medal==null)return;
            if(!medal.gameObject.activeSelf){medal.gameObject.SetActive(true);medalClock=0;}
            medalClock+=delta;
            medal.localRotation=Quaternion.Euler(4f*Mathf.Sin(medalClock*.7f),Mathf.Sin(medalClock*.45f)*24f,0)*medalFace;
            medal.localPosition=MedalAnchor+Vector3.up*(Mathf.Sin(medalClock*.85f)*.012f);
            if(stars!=medalStars){medalStars=stars;ApplyGrade(stars);}
        }
        private void BuildMedal()
        {
            var catalog=Resources.Load<HarborTripoModels>("HarborTripoModels");
            if(catalog==null)return;
            var entry=catalog.Find("victory_medal");
            if(entry==null)return;
            medal=Instantiate(entry.Prefab,anchor,false).transform;
            medal.name="Victory medal";
            medal.localPosition=MedalAnchor;
            medal.localScale=Vector3.one*3.4f;
            // The medal is a flat disc: its authored normal is the local X axis, so the facing
            // is measured and turned toward the player instead of guessed from a yaw angle.
            // The reverse of the disc faced us first, so it is turned about the vertical to
            // show the embossed obverse with the anchor relief.
            medalFace=Quaternion.FromToRotation(medal.localRotation*Vector3.right,Vector3.forward)*medal.localRotation;
            foreach(var target in medal.GetComponentsInChildren<Renderer>(true)){medalMaterial=target.material;break;}
            var glow=new GameObject("Medal glow",typeof(Light));glow.transform.SetParent(anchor,false);
            glow.transform.localPosition=MedalAnchor+Vector3.forward*.24f;
            medalLight=glow.GetComponent<Light>();
            medalLight.type=LightType.Point;medalLight.range=.9f;medalLight.shadows=LightShadows.None;
            medal.gameObject.SetActive(false);
        }
        private void ApplyGrade(int stars)
        {
            var grade=MedalGrade.For(stars);
            var tint=new Color(grade.R,grade.G,grade.B);
            if(medalMaterial!=null)
            {
                // The anchor, gear and enamel live in the base map rather than the geometry,
                // so the grade is a tint over that map plus a matching light, not a repaint.
                // Pointing emission at the base map multiplied the bronze texture into the glow,
                // so every grade came out rust red. The grade glows on tint alone.
                medalMaterial.SetTexture("_EmissionMap",null);
                medalMaterial.SetColor("_BaseColor",new Color(.55f+tint.r*.45f,.55f+tint.g*.45f,.55f+tint.b*.45f));
                medalMaterial.EnableKeyword("_EMISSION");
                // At night the quay is lit red, and a polished metal disc simply mirrors it — the
                // grade has to carry its own light or every tier reads as rust.
                medalMaterial.SetFloat("_Metallic",.45f);
                medalMaterial.SetColor("_EmissionColor",tint*(.06f+grade.Glow*.52f));
                medalMaterial.globalIlluminationFlags=MaterialGlobalIlluminationFlags.None;
            }
            if(medalLight!=null){medalLight.color=tint;medalLight.intensity=.55f+grade.Glow*4.2f;}
        }
        public void ShowElite(string name,bool down=false)
        {
            if(eliteAlert==null||string.IsNullOrEmpty(name))return;
            Set(eliteAlertText,eliteName(name,down));
            if(eliteTag!=null)Set(eliteTag,down?"精英击破":"精英出现");
            eliteRemaining=2.8f;eliteAlert.SetActive(true);eliteAlertGroup.alpha=1;
        }
        // The creature name is a bare Chinese word, so the strip reads as a sentence.
        private static string eliteName(string name,bool down)=>name+(down?" 已击倒":" 已登陆");
        private void UpdateEliteAlert(float delta,bool menuVisible)
        {
            if(eliteAlert==null)return;
            if(eliteRemaining<=0||menuVisible){eliteAlert.SetActive(false);return;}
            eliteRemaining=Mathf.Max(0,eliteRemaining-delta);
            // Appears at full strength straight away and only fades out at the tail, so the
            // warning is legible on the very frame the elite lands.
            eliteAlertGroup.alpha=Mathf.Clamp01(eliteRemaining/.4f);eliteAlert.SetActive(eliteRemaining>0);
        }
        public void ShowStage(CampaignStage stage,int wave)
        {
            Set(stageNumber,$"关卡 {wave:00} / {CampaignStage.Count:00}");Set(stageName,stage.Name);Set(stageBrief,stage.Brief);
            stageRemaining=2.1f;stageBanner.SetActive(true);stageBannerGroup.alpha=0;
        }
        private void UpdateStageBanner(float delta,bool menuVisible)
        {
            if(stageRemaining<=0||menuVisible){stageBanner.SetActive(false);return;}
            stageRemaining=Mathf.Max(0,stageRemaining-delta);
            float fadeIn=Mathf.Clamp01((2.1f-stageRemaining)/.18f),fadeOut=Mathf.Clamp01(stageRemaining/.32f);
            stageBannerGroup.alpha=Mathf.Min(fadeIn,fadeOut);stageBanner.SetActive(stageRemaining>0);
        }
        public void ShowHit(bool precision,bool killed,int points,int combo,bool practice,bool ammoRefunded=false,bool overdrive=false)
        {
            string text=practice?"练习命中":precision?"精准命中":"命中";
            if(killed)text+=" · 击破";
            if(!practice)text+=$"  +{points}";
            if(combo>=2)text+=$"  连击 ×{combo}";
            if(ammoRefunded)text+="  +1 能量弹";
            if(overdrive)text+="  火力超载";
            Set(hitText,text);hitRemaining=.8f;
        }
        public void ClearHit(){hitRemaining=0;if(hitText!=null)hitText.gameObject.SetActive(false);}
        public void Damaged(){damageAlpha=.22f;}
        private void PlaceStation()
        {
            anchor.position=view.position;
            Vector3 forward=Vector3.ProjectOnPlane(view.forward,Vector3.up);
            anchor.rotation=Quaternion.LookRotation(forward.sqrMagnitude>.01f?forward:Vector3.forward,Vector3.up);
        }
        private RectTransform Canvas(string name,Vector2 size,Vector3 position,float scale,bool headLocked=false)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(Canvas));go.transform.SetParent(headLocked?view:anchor,false);
            var rect=go.GetComponent<RectTransform>();rect.sizeDelta=size;rect.localPosition=position;rect.localScale=Vector3.one*scale;
            go.GetComponent<Canvas>().renderMode=RenderMode.WorldSpace;
            return rect;
        }
        private Image Panel(Transform parent,string name,Vector2 position,Vector2 size,Color color)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(Image));go.transform.SetParent(parent,false);
            var rect=go.GetComponent<RectTransform>();rect.sizeDelta=size;rect.anchoredPosition=position;
            var image=go.GetComponent<Image>();image.color=color;image.raycastTarget=false;return image;
        }
        private Text Label(Transform parent,string value,Vector2 position,Vector2 size,int fontSize,Color color,TextAnchor alignment=TextAnchor.MiddleLeft)
        {
            var go=new GameObject("Text",typeof(RectTransform),typeof(Text));go.transform.SetParent(parent,false);
            var rect=go.GetComponent<RectTransform>();rect.sizeDelta=size;rect.anchoredPosition=position;
            var text=go.GetComponent<Text>();text.font=font;text.fontSize=fontSize;text.color=color;
            text.text=value;text.alignment=alignment;text.raycastTarget=false;
            text.horizontalOverflow=HorizontalWrapMode.Wrap;text.verticalOverflow=VerticalWrapMode.Overflow;
            return text;
        }
        private HarborButton Button(Transform parent,string label,Vector2 position,Vector2 size,Action action)
        {
            Image surface=Panel(parent,label,position,size,new Color(.12f,.31f,.36f,.98f));
            var button=surface.gameObject.AddComponent<HarborButton>();button.Click=action;button.Surface=surface;
            var collider=surface.gameObject.AddComponent<BoxCollider>();collider.size=new Vector3(size.x,size.y,12);collider.center=new Vector3(0,0,-8);
            Label(surface.transform,label,Vector2.zero,size,29,cream,TextAnchor.MiddleCenter);
            return button;
        }
        private static void Set(Text label,string value){if(label.text!=value)label.text=value;}
        // The stars already name the run; the medal name says what was hung on the wall.
        private static string resultMedalSuffix(int stars)
        { string title=MedalGrade.For(stars).Title; return title.Length==0?"":" · "+title; }
        private static string Stars(int value)
        {
            value=Mathf.Clamp(value,0,3);return new string('★',value)+new string('☆',3-value);
        }
    }
}
