// Draws the dark modules of a QR code. Modules that change grow or shrink, from the center outwards.
Shader "UI/QrModules"
{
    Properties
    {
        // One pixel per module: red is the scale it starts from, green the scale it ends with
        [NoScaleOffset] _MainTex ("Modules", 2D) = "black" {}
        _Growing ("Seconds a module takes to change", Float) = 0.26
        _Spreading ("Seconds to reach the corners", Float) = 0.38
        [HideInInspector] _Elapsed ("Elapsed", Float) = 0

        [HideInInspector] _StencilComp ("Stencil Comparison", Float) = 8
        [HideInInspector] _Stencil ("Stencil ID", Float) = 0
        [HideInInspector] _StencilOp ("Stencil Operation", Float) = 0
        [HideInInspector] _StencilWriteMask ("Stencil Write Mask", Float) = 255
        [HideInInspector] _StencilReadMask ("Stencil Read Mask", Float) = 255
        [HideInInspector] _ColorMask ("Color Mask", Float) = 15
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float _Growing;
            float _Spreading;
            float _Elapsed;

            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.uv = v.uv;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float size = _MainTex_TexelSize.z;
                float2 grid = i.uv * size;
                float2 cell = clamp(floor(grid), 0, size - 1);
                float2 scales = tex2Dlod(_MainTex, float4((cell + 0.5) / size, 0, 0)).rg;

                // Same steps as QrCodeView.CurrentScale
                float middle = (size - 1) * 0.5;
                float delay = length(cell - middle) / (middle * 1.41421356) * _Spreading;
                float t = saturate((_Elapsed - delay) / _Growing);
                float scale = lerp(scales.r, scales.g, 1 - pow(1 - t, 3));

                // 0 at the center of the module, 1 at its edges
                float2 offset = abs(grid - cell - 0.5) * 2;
                float smoothing = max(fwidth(grid.x), fwidth(grid.y)) * 2;
                float inside = saturate((scale - max(offset.x, offset.y)) / smoothing + 0.5);
                // Full modules touch each other, so their edges must not be smoothed
                inside = scale > 0.999 ? 1 : inside * step(0.001, scale);

                return fixed4(i.color.rgb, i.color.a * inside);
            }
            ENDCG
        }
    }
}
