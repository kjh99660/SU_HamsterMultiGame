Shader "Hamster/Tobacco smoke"
{
    Properties { [PerRendererData] _Phase("Phase", Float) = 0 }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "DisableBatching"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_local WISP BILLOWS VORTEX SCORCH
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Phase;
            CBUFFER_END

            struct Attributes
            {
                float3 pos:POSITION;
                float3 normal:NORMAL;
                float2 uv:TEXCOORD0;
                float2 sizePhase:TEXCOORD1;
            };
            struct Varyings
            {
                float4 pos:SV_POSITION;
                float2 uv:TEXCOORD0;
                float3 local:TEXCOORD1;
                float3 shade:TEXCOORD2;
                half fog:TEXCOORD3;
            };

            float SmokeHash(float2 p)
            {
                float3 q = frac(p.xyx * float3(0.1113, 0.1031, 0.1099));
                q += dot(q, q.yzx + 33.33);
                return frac((q.x + q.y) * q.z);
            }
            float ValueNoise(float2 p)
            {
                float2 f = frac(p);
                f = f * f * (3 - 2 * f);
                float2 k = floor(p);
                return lerp(lerp(SmokeHash(k), SmokeHash(k + float2(1,0)), f.x),
                            lerp(SmokeHash(k + float2(0,1)), SmokeHash(k + 1), f.x), f.y);
            }
            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                float3 p = TransformObjectToWorld(v.pos);
                float t = _Time.y;
                float scale = length(TransformObjectToWorldDir(float3(1,0,0), false));
                o.uv = v.uv;
                o.local = v.pos;
                #if defined(VORTEX)
                    float swell = sin(19 * v.pos.x + t * 3) * cos(23 * v.pos.y - t * 4);
                    float3 n = TransformObjectToWorldNormal(v.normal);
                    p += n * (scale * 0.014 * swell);
                    o.shade = float3(dot(n, GetWorldSpaceNormalizeViewDir(p)), n.y, swell);
                #elif defined(SCORCH)
                    p = TransformObjectToWorld(float3(v.uv.x - 0.5, 0, v.uv.y - 0.5));
                #else
                    float3 right = UNITY_MATRIX_I_V._m00_m10_m20;
                    float3 up = UNITY_MATRIX_I_V._m01_m11_m21;
                    #if defined(BILLOWS)
                        float a = v.sizePhase.y;
                        float2 offset = (v.uv - 0.5) * v.sizePhase.x;
                        offset += float2(0.08 * sin(t * 1.5 + a), 0.1 * sin(t * 1.2 + a * 2));
                        o.shade = float3(a, v.pos.y, saturate(scale));
                    #else
                        float2 offset = (v.uv - float2(0.5,0.10)) * float2(0.24,0.37);
                        float3 axis = TransformObjectToWorldDir(float3(0,0,1));
                        offset.x += dot(axis, right) * 0.15 * (v.uv.y - 0.10);
                        o.shade = float3(0, 0, saturate(scale));
                    #endif
                    p += (right * offset.x + up * offset.y) * scale;
                #endif
                o.pos = TransformWorldToHClip(p);
                o.fog = ComputeFogFactor(o.pos.z);
                return o;
            }

            half4 Frag(Varyings i):SV_Target
            {
                float t = _Time.y;
                float2 q = i.uv * 2 - 1;
                half4 c;
                #if defined(WISP)
                    t += _Phase;
                    // Two curling filaments break up as they rise. The warm glow stays at the tip.
                    float h = i.uv.y - 0.10;
                    float x = q.x;
                    float2 drift = float2(x * 3, h * 7 - t * 1.6);
                    float n = ValueNoise(drift) - 0.5;
                    float bend = h * (0.46 * sin(10 * h - t * 2.7) + 0.29 * sin(15 * h - t * 1.4) + 0.45 * n);
                    float w = 0.049 + max(0, h) * (0.37 + 0.20 * n);
                    float a = (x - bend) / w;
                    float b = (x - bend * 0.52 - 0.24 * h * sin(18*h - 2*t)) / w;
                    float density = 0.39 * exp2(-1.7*a*a) + 0.18 * exp2(-6*b*b);
                    density *= smoothstep(0,0.055,h) * (1-smoothstep(0.14,0.88,h)) * (1 + n);
                    density *= (1-smoothstep(0.75,1,abs(x))) * lerp(0.4,1,i.shade.z);
                    float glow = exp2(-58*x*x - 560*h*h) * (0.38 + 0.13*sin(5*t));
                    c = half4(lerp(half3(0.76,0.81,0.86), half3(1,0.22,0.028), saturate(glow*3)), saturate(density+glow));
                #elif defined(VORTEX)
                    float n = ValueNoise(i.local.xy * 14 + float2(0.4*t,1.1*t));
                    float rim = saturate(i.shade.x);
                    float light = saturate(0.57 + 0.26*i.shade.y + (n - 0.5)*0.4 + i.shade.z*0.09);
                    c = half4(lerp(half3(0.36,0.42,0.50),half3(1,0.99,0.93),light),
                              (0.60 + n * 0.34) * smoothstep(-0.07,0.62,rim));
                #elif defined(BILLOWS)
                    // Soft overlapping puffs with a broken, slightly brighter top edge.
                    float2 flow = q * 2.45 + float2(i.shade.x, i.shade.x - t * 0.41);
                    float n = ValueNoise(flow) * 0.72 + ValueNoise(2.3 * flow + t * 0.32) * 0.28;
                    float d = length(q) + 0.33 * (n - 0.5);
                    float light = saturate(i.shade.y*0.26 + q.y*0.24 + n*0.35 + smoothstep(0.5,0.86,d)*0.2);
                    c = half4(lerp(half3(0.23,0.27,0.32),half3(0.92,0.92,0.89),light),
                              (1-smoothstep(0.44,0.88,d)) * (0.49 + 0.4*n) * i.shade.z);
                #else
                    float d = length(q);
                    float fire = 0.64 + 0.36*sin(t*6);
                    float edge = (1-smoothstep(0.018,0.055,abs(d-0.89))) * fire;
                    c = half4(lerp(half3(0.53,0.036,0.008),half3(1,0.31,0.018),edge),
                              saturate(0.49*(1-smoothstep(0.38,1,d))+edge));
                #endif
                c.rgb = MixFog(c.rgb,i.fog);
                return c;
            }
            ENDHLSL
        }
    }
}
