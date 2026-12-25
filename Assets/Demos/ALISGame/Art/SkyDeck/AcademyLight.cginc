// The same two light bands as the pilot, with cool skylight on shadowed planes.
inline float3 AcademyLight(float d, float visibility) {
    float day=.54*smoothstep(-.08,.08,d)+.46*saturate(d*1.2);
    float3 sun=lerp(float3(.58,.69,.85),float3(1.07,1.045,1.02),day);
    return sun*lerp(float3(.66,.78,.93),1,visibility);
}

inline float3 CampusLight(float3 rgb, float3 world, float3 n) {
    float distanceFade=smoothstep(9.5,18,max(abs(world.x)*.73,abs(world.z)));
    float sky=saturate(n.y*.5+.5);
    float3 tone=lerp(float3(.83,.88,1.02),float3(1.016,1,.986),sky);
    float luma=dot(rgb,float3(.2126,.7152,.0722));
    rgb=lerp(rgb,luma.xxx,.065)*tone;
    // The deck stays clear around the pilot. Buildings recede into sky colour.
    return lerp(rgb,float3(.54,.75,.965),distanceFade*.45);
}
