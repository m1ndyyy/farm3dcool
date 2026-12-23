Shader "Farm3D/CoastalWater"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "Lighting.cginc"

            struct Waves {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                float2 shore : TEXCOORD1;
                UNITY_FOG_COORDS(2)
            };

            Waves vert(float4 vertex : POSITION, float2 uv : TEXCOORD0)
            {
                Waves o;
                float t = _Time.y;
                float2 p = vertex.xz;
                float swell = sin(dot(p,float2(.67,.38)) + t*1.35);
                float ripple = sin(dot(p,float2(-.81,1.26)) - t*1.76 + uv.y*3);
                vertex.y += .16*swell + .12*ripple + .16*(uv.y-.5);
                o.world = mul(unity_ObjectToWorld, vertex).xyz;
                o.pos = UnityObjectToClipPos(vertex);
                o.shore = float2(uv.x, uv.y + .3*swell + .25*ripple);
                UNITY_TRANSFER_FOG(o,o.pos);
                return o;
            }

            half4 frag(Waves i) : SV_Target
            {
                float3 n = normalize(cross(ddy(i.world), ddx(i.world)));
                n *= sign(n.y);
                float3 l = normalize(_WorldSpaceLightPos0.xyz);
                float facet = saturate(.44 + dot(n.xz, float2(1.7,-1.2)));
                float depth = smoothstep(0, 17, i.shore.x + i.shore.y);
                half3 sea = lerp(half3(.035,.46,.43), half3(.003,.052,.13),depth);
                sea *= .52 + 1.08*facet;
                sea += half3(.036,.105,.15)*pow(facet,3);
                float foam = 1 - smoothstep(.08,.31,i.shore.x - 1.38*i.shore.y);
                sea = lerp(sea, half3(.72,.95,.89),foam);
                float3 view = lerp(normalize(_WorldSpaceCameraPos.xyz-i.world),UNITY_MATRIX_V[2].xyz,unity_OrthoParams.w);
                float spec = pow(saturate(dot(n,normalize(l+view))),110);
                half3 light = .12 + .82*_LightColor0.rgb;
                half4 col = half4(sea*light + spec*_LightColor0.rgb*.78,1);
                UNITY_APPLY_FOG(i.fogCoord,col);
                return col;
            }
            ENDCG
        }
    }
}
