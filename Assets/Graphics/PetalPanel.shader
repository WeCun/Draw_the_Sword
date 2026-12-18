Shader "Sword/PetalPanel"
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

            // 沿两侧渐隐，金色细线只在中间保留，面板可以适应不同宽度的战斗文字。
            half4 Frag(Varying input) : SV_Target
            {
                float2 d = abs(input.uv - 0.5) * 2;
                half feather = 1 - smoothstep(0.76, 1.0, d.x + 0.04 * d.y);
                half edge = smoothstep(0.955, 0.993, d.y) * (1 - d.x);
                half4 c = input.color;
                c.rgb = lerp(c.rgb * (1.12 - 0.24 * d.y), half3(1.0, 0.76, 0.39), edge * 0.88);
                c.a *= feather;
                return half4(c.rgb * c.a, c.a);
            }
            ENDCG
        }
    }
}
