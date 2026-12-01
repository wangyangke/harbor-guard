using System;
using UnityEngine;
using UnityEngine.UI;

namespace HarborGuard
{
    public sealed class HarborButton : MonoBehaviour
    {
        public Action Click;
        public Image Surface;
        public Color NormalColor=new Color(.12f,.31f,.36f,.98f);
        public Color HoverColor=new Color(.24f,.68f,.66f,.98f);
        public void Hover(bool hovered) { if(Surface!=null)Surface.color=hovered?HoverColor:NormalColor; }
    }
}
