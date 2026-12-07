Shader "UI/PaperRounded"
{
 Properties
 {
  [PerRendererData] _MainTex("Sprite",2D)="white"{}
  _PaperTex("Paper RGB",2D)="white"{}
  _UsePaper("Use paper",Float)=0
  _Tint("Fill",Color)=(1,1,1,1)
  _Radius("Radius",Float)=12
  _RectSize("Size",Vector)=(100,100,0,0)
  _StencilComp("Stencil Comparison",Float)=8
  _Stencil("Stencil ID",Float)=0
  _StencilOp("Stencil Operation",Float)=0
  _StencilWriteMask("Stencil Write Mask",Float)=255
  _StencilReadMask("Stencil Read Mask",Float)=255
  _ColorMask("Color Mask",Float)=15
  [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip("Use Alpha Clip",Float)=0
 }
 SubShader
 {
  Tags{"Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="False"}
  Stencil{Ref[_Stencil] Comp[_StencilComp] Pass[_StencilOp] ReadMask[_StencilReadMask] WriteMask[_StencilWriteMask]}
  Cull Off Lighting Off ZWrite Off ZTest[unity_GUIZTestMode]
  Blend SrcAlpha OneMinusSrcAlpha
  ColorMask[_ColorMask]
  Pass
  {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.0
   #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
   #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
   #include "UnityCG.cginc"
   #include "UnityUI.cginc"
   struct appdata {float4 vertex:POSITION;fixed4 color:COLOR;float2 uv:TEXCOORD0;};
   struct v2f {float4 vertex:SV_POSITION;fixed4 color:COLOR;float2 uv:TEXCOORD0;float4 local:TEXCOORD1;};
   sampler2D _PaperTex;float _UsePaper,_Radius;float4 _RectSize,_ClipRect;fixed4 _Tint;
   v2f vert(appdata v){v2f o;o.local=v.vertex;o.vertex=UnityObjectToClipPos(v.vertex);o.color=v.color;o.uv=v.uv;return o;}
   fixed4 frag(v2f i):SV_Target
   {
    float2 halfSize=_RectSize.xy*.5;
    float radius=min(_Radius,min(halfSize.x,halfSize.y));
    float2 q=abs((i.uv-.5)*_RectSize.xy)-halfSize+radius;
    float distance=length(max(q,0))+min(max(q.x,q.y),0)-radius;
    float aa=max(fwidth(distance),.0001);
    float coverage=saturate(.5-distance/aa);
    fixed4 colour=i.color*_Tint;
    if(_UsePaper>.5)colour.rgb*=tex2D(_PaperTex,saturate(i.uv)).rgb;
    colour.a*=coverage;
    #ifdef UNITY_UI_CLIP_RECT
    colour.a*=UnityGet2DClipping(i.local.xy,_ClipRect);
    #endif
    #ifdef UNITY_UI_ALPHACLIP
    clip(colour.a-.001);
    #endif
    return colour;
   }
   ENDCG
  }
 }
}
