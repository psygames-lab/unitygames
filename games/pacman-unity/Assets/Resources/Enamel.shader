Shader "PearlDrift/Enamel"
{
    Properties { _BaseColor("Color", Color)=(1,1,1,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor;
            CBUFFER_END
            struct V { float4 pos:SV_POSITION; float3 world:TEXCOORD0; float3 normal:TEXCOORD1; };
            V vert(float3 vertex:POSITION,float3 normal:NORMAL) {
                V o;
                o.world=TransformObjectToWorld(vertex);
                o.pos=TransformWorldToHClip(o.world);
                o.normal=TransformObjectToWorldNormal(normal);
                return o;
            }
            half4 frag(V i):SV_Target {
                float3 n=normalize(i.normal);
                float3 v=GetWorldSpaceNormalizeViewDir(i.world);
                float2 u=i.world.xz;
                float a=dot(u,float2(.68,-.35));
                float t=_Time.y*.58;
                float d=sin(u.x*3.7+sin(u.y*5.+t)+t)+sin(u.y*5.8+sin(u.x*3-t));
                float width = max(fwidth(d),.02);
                float ripples=1-smoothstep(.02,.12+width,abs(d));
                float beam=.5+.5*sin(1.58*a+.6*sin(a*2+t)+t);
                float fresnel=pow(1-saturate(dot(v,n)),3);
                float3 l=normalize(float3(-.6,.88,.18));
                float3 c=_BaseColor.rgb*(.32+.63*saturate(dot(n,l)));
                c*=.65+.30*beam+.17*sin(u.y*.51+t);
                c+=float3(.1,.44,.48)*(beam*.42+.25)*ripples*saturate(n.y);
                c+=pow(saturate(dot(n,normalize(l+v))),36)*float3(.78,.98,1)*.56;
                c+=fresnel*float3(.09,.42,.38);
                c+=pow(saturate(dot(n,normalize(float3(.15,.5,-.65)))),20)*float3(.41,.86,.8);
                return half4(c,1);
            }
            ENDHLSL
        }
    }
}
