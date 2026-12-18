Shader "Sword/SpiritMist"
{
    Properties
    {
        [PerRendererData] _MainTex ("纹理", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"

            struct Vertex
            {
                float4 position : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varying
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            Varying Vert(Vertex input)
            {
                Varying output;
                output.position = UnityObjectToClipPos(input.position);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            // 用网格坐标生成固定的萤光点，靠近边界时熄灭，避免换格闪烁。
            half Motes(float2 position, float time)
            {
                float2 cell = floor(position);
                float2 noise = frac(cell * float2(0.3141, 0.1379));
                noise += dot(noise, noise.yx + 19.67);
                noise = frac(noise * noise.yx + noise);
                float2 offset = frac(position) - 0.2 - 0.6 * noise;
                half spot = saturate(1 - dot(offset, offset) * 58);
                half blink = saturate(0.47 + 0.52 * sin(noise.x * 45 + time * 1.65));
                return blink * (0.18 * spot * spot + 0.96 * saturate(spot * 22 - 21));
            }

            half4 Frag(Varying input) : SV_Target
            {
                float2 uv = input.uv;
                float t = _Time.y;
                float2 q = uv - 0.5;
                float2 p = float2(q.x * _ScreenParams.x / _ScreenParams.y, q.y);
                // 顺着冠层的透光方向平移光束，下半屏衰减，保留地形和战斗预警的对比度。
                float x = p.x + p.y * 0.44;
                half bands = 0.5 + 0.23 * sin(34 * x + t * 0.28) + 0.19 * sin(56 * x - t * 0.24) + 0.08 * sin(113 * x + t * 0.43);
                half light = bands * bands * 0.18 * uv.y * saturate(1.1 - abs(x) * 1.45);
                half dust = Motes(p * 9 + float2(0.14, -0.21) * t, t);
                dust += 0.55 * Motes(p * 15 + float2(-0.31, -0.45) * t, t + 7);
                half shade = smoothstep(0.07, 0.53, dot(q, q)) * 0.58;
                half3 glow = input.color.rgb * light + half3(1.0, 0.78, 0.38) * dust;
                return half4(glow + shade * half3(0.006, 0.015, 0.052), shade) * input.color.a;
            }
            ENDCG
        }
    }
}
