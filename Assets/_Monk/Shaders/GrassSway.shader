// Grass blades that sway in the breeze: a vertex wave that grows toward the tip, with a simple green gradient.
Shader "Monk/GrassSway"
{
    Properties
    {
        _BaseColor ("Root Colour", Color) = (0.12, 0.3, 0.1, 1)
        _TipColor ("Tip Colour", Color) = (0.55, 0.75, 0.25, 1)
        _Sway ("Sway", Float) = 0.35
        _Speed ("Speed", Float) = 1.6
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _BaseColor, _TipColor;
            float _Sway, _Speed;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 pos : SV_POSITION; float h : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            v2f vert (appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float4 world = mul(unity_ObjectToWorld, v.vertex);
                float tip = saturate(v.vertex.y + 0.5);
                float wave = sin(_Time.y * _Speed + world.x * 0.35 + world.z * 0.27) + 0.5 * sin(_Time.y * _Speed * 1.9 + world.z * 0.6);
                world.x += wave * _Sway * tip;
                world.z += cos(_Time.y * _Speed * 0.8 + world.x * 0.3) * _Sway * 0.5 * tip;
                o.pos = mul(UNITY_MATRIX_VP, world);
                o.h = tip;
                return o;
            }
            fixed4 frag (v2f i) : SV_Target { return lerp(_BaseColor, _TipColor, i.h); }
            ENDCG
        }
    }
}
