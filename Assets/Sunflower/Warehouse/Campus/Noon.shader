Shader "Sunflower/Sky"
{
 Properties
 {
   _High ("Upper sky", Color) = (.24,.57,.79,1)
   _Low ("Horizon", Color) = (1,.87,.66,1)
   _Cloud ("Clouds", Color) = (1,.97,.86,1)
 }
 SubShader
 {
   Tags {"Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline"}
   Cull Off ZWrite Off
   Pass
   {
     HLSLPROGRAM
     #pragma vertex Vert
     #pragma fragment Frag
     #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
     #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
     CBUFFER_START(UnityPerMaterial)
     float4 _High, _Low, _Cloud;
     CBUFFER_END
     // Midday, twilight, night and sunrise. Zero keeps the authored afternoon sky.
     float4 _SunflowerTime;
     struct Vary {float4 pos: SV_POSITION; float3 dir:TEXCOORD0;};
     Vary Vert(float4 p:POSITION)
     {
       Vary o; o.pos=TransformObjectToHClip(p.xyz);o.dir=p.xyz;return o;
     }
     float hash21(float2 p) {p=frac(p*float2(.1031,.11369));p+=dot(p,p.yx+19.19);return frac((p.x+p.y)*p.x);}
     float cloud(float2 p) {
       float2 a=floor(p),f=frac(p);f=f*f*(3.-2.*f);
       return lerp(lerp(hash21(a),hash21(a+float2(1,0)),f.x),lerp(hash21(a+float2(0,1)),hash21(a+1),f.x),f.y);
     }
     half4 Frag(Vary i):SV_Target
     {
       float3 d=normalize(i.dir);
       float noon=_SunflowerTime.x, dusk=_SunflowerTime.y, night=_SunflowerTime.z;
       float dawn=_SunflowerTime.w;
       float3 high=lerp(_High.rgb,float3(.055,.34,.83),noon);
       float3 low=lerp(_Low.rgb,float3(.67,.88,1),noon);
       float3 clouds=lerp(_Cloud.rgb,float3(1,1,1),noon);
       high=lerp(high,float3(.155,.081,.31),dusk)+dawn*float3(0,.12,.25);
       low=lerp(low,float3(1.6,.29,.09),dusk)+dawn*float3(-.44,.24,.27);
       clouds=lerp(clouds,float3(1.25,.42,.24),dusk)+dawn*float3(0,.21,.26);
       high=lerp(high,float3(.005,.011,.046),night);
       low=lerp(low,float3(.057,.105,.235),night);
       clouds=lerp(clouds,float3(.043,.073,.16),night);
       float3 c=lerp(low,high,saturate(1-exp(-max(0,d.y)*4.8)));
       float2 p=d.xz/max(.05,d.y)*float2(.94,1.6);
       float v=cloud(p)*.68+cloud(p*2.8)*.23+cloud(p*7.1)*.09;
       float f=smoothstep(.11,.33,d.y);
       if(night>0)
       {
         // Project onto the sky hemisphere so stars stay put as the camera turns.
         float2 grid=d.xz/(1+max(0,d.y))*92;
         float2 cell=floor(grid);
         float2 offset=frac(grid)-.2-.6*float2(hash21(cell+7),hash21(cell+17));
         float stars=(1-smoothstep(.03,.14,length(offset)))*step(.93,hash21(cell));
         c+=stars*night*smoothstep(.06,.35,d.y)*float3(.81,.9,1);
       }
       c=lerp(c,clouds*.77,smoothstep(.574,.59,v)*f*.77);
       c=lerp(c,clouds,smoothstep(.615,.625,v)*f*.97);
       float s=saturate(dot(d,GetMainLight().direction));
       float3 halo=lerp(float3(.42,.3024,.1764),float3(.62,.17,.038),dusk);
       halo=lerp(halo,float3(.06,.12,.28),night);
       float3 disc=lerp(float3(2.6,2.6,2.6),float3(1.18,1.55,2.2),night);
       return half4(c+pow(s,lerp(24,100,night))*halo+step(.99934,s)*disc,1);
     }
     ENDHLSL
   }
 }
}
