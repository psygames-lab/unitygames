Shader "PearlDrift/Lagoon"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            struct V { float4 pos:SV_POSITION; float3 world:TEXCOORD0; };
            V vert(float3 vertex : POSITION) {
                V o;
                o.world = TransformObjectToWorld(vertex);
                o.pos = TransformWorldToHClip(o.world);
                return o;
            }
            float2 rand2(float2 p) {
                float3 q = frac(p.xyx * float3(.1031,.11369,.13787));
                q += dot(q,q.yzx+19.19);
                return frac((q.xx+q.yz)*q.zy);
            }
            half4 frag(V i) : SV_Target {
                float t = _Time.y * .46;
                float2 uv = i.world.xz;
                float2 p = uv*.83 + .14*sin(uv.yx*2+t) + .052*cos(uv.xy*5-t) + .03*sin(uv.yx*9-t);
                float2 cell = floor(p);
                float2 f = frac(p);
                float near = 5, next = 5;
                [unroll] for(int a=-1;a<=1;a++)
                [unroll] for(int b=-1;b<=1;b++){
                    float2 o=float2(a,b);
                    float2 d=o+.5+.34*sin(t+6.283*rand2(cell+o))-f;
                    float l=dot(d,d);
                    next=min(next,max(near,l));
                    near=min(near,l);
                }
                float caustic=pow(saturate(1-(next-near)),14);
                float depth=saturate(length(uv*float2(.08,.135))*.8);
                float light=.48+.25*sin(uv.x*.83-uv.y*.42+t)+.25*sin(uv.x*1.91-uv.y+t*.5);
                float3 base=lerp(float3(.002,.049,.163),float3(.001,.008,.053),depth);
                base+=float3(.0,.036,.085)*light;
                base+=float3(.028,.20,.34)*caustic*caustic*(.03+.46*light);
                base+=float3(.0,.028,.054)*saturate(1-near*2);
                float2 grain=rand2(floor(uv*34));
                base+=smoothstep(.994,1,grain.x)*grain.y*float3(.06,.25,.28);
                half shade=MainLightRealtimeShadow(TransformWorldToShadowCoord(i.world));
                return half4(base*(.42+.58*shade),1);
            }
            ENDHLSL
        }
    }
}
