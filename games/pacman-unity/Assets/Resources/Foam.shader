Shader "PearlDrift/Foam"
{
    Properties { _Color("Tint",Color)=(1,1,1,1) _Ring("Ring",Float)=0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" }
        Pass
        {
            ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 _Color;
            float _Ring;
            struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            V vert(float3 vertex:POSITION,float2 uv:TEXCOORD0) {
                V o; o.pos=TransformObjectToHClip(vertex); o.uv=uv*2-1; return o;
            }
            float4 frag(V i):SV_Target {
                float d=length(i.uv);
                float a=_Ring>0 ? saturate(1-abs(d-.93)*_Ring) : pow(saturate(1-d*d),3);
                return float4(_Color.rgb,_Color.a*a);
            }
            ENDHLSL
        }
    }
}
