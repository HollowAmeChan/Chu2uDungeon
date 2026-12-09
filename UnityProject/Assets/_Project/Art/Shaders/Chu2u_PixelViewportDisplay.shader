Shader "UI/Chu2u_PixelViewportDisplay"
{
    Properties
    {
        [PerRendererData] _MainTex ("World",2D)="white"{}
        _StencilComp ("Stencil comparison",Float)=8
        _Stencil ("Stencil reference",Float)=0
        _StencilOp ("Stencil operation",Float)=0
        _StencilWriteMask ("Stencil write mask",Float)=255
        _StencilReadMask ("Stencil read mask",Float)=255
        _ColorMask ("Color mask",Float)=15
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            sampler2D _MainTex;
            float4 _VisibleSize, _BufferSize, _SubpixelOffset, _ClipRect;
            float4 _CropOrigin;
            float _OverscanPx, _SharpMode;
            struct Mesh { float4 pos:POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            struct Varyings { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float2 local:TEXCOORD1; fixed4 color:COLOR; };
            Varyings vert(Mesh v)
            {
                Varyings o; o.pos=UnityObjectToClipPos(v.pos); o.local=v.pos.xy; o.uv=v.uv; o.color=v.color; return o;
            }
            fixed4 frag(Varyings i):SV_Target
            {
                float2 origin = _CropOrigin.z > 0.5 ? _CropOrigin.xy : float2(_OverscanPx, _OverscanPx);
                float2 p = origin + i.uv * _VisibleSize.xy + _SubpixelOffset.xy;
                float2 width=max(fwidth(p),.0001);
                float2 edge=floor(p+.5);
                float2 sharp=edge-.5+smoothstep(-width*.5,width*.5,p-edge);
                float2 samplePx=_SharpMode>.5 ? sharp : floor(p)+.5;
                fixed4 col=tex2D(_MainTex,samplePx/_BufferSize.xy);
                col.a=1;
                col*=i.color;
                #ifdef UNITY_UI_CLIP_RECT
                    col.a*=UnityGet2DClipping(i.local,_ClipRect);
                #endif
                return col;
            }
            ENDCG
        }
    }
}
