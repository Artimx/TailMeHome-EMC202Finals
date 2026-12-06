
Shader "UI/IrisTransition"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Radius ("Iris Radius", Range(0, 1.5)) = 1.5
        _Softness ("Edge Softness", Range(0, 0.1)) = 0.01
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
            "CanUseSpriteAtlas" = "True"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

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
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            sampler2D _MainTex;
            fixed4 _Color;
            float _Radius;
            float _Softness;

            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color * _Color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                // Start with a fully opaque black overlay.
                fixed4 color = fixed4(0, 0, 0, 1);

                // Fully closed: keep the entire screen black.
                if (_Radius <= 0.001)
                {
                    return color;
                }

                // Correct for screen aspect ratio.
                float2 centered = (i.uv - 0.5) *
                    float2(_ScreenParams.x / _ScreenParams.y, 1.0);

                // Calculate distance from the center.
                float distance = length(centered);

                // Determine the transparent circular opening.
                float softness = max(_Softness, 0.0001);

                float opening = 1.0 - smoothstep(
                    _Radius - softness,
                    _Radius + softness,
                    distance
                );

                // Transparent inside the circle, black outside.
                color.a = 1.0 - opening;

                return color;
            }

            ENDCG
        }
    }
}
