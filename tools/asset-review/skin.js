// Approximate shallow, wavelength-dependent diffusion from the first
// moment of the nearby normals. Stored in head space at a 2.4 mm scale.
// Only the diffuse term is filtered. Leave the microfacet reflection alone.
import { ShaderChunk } from 'three'

export function skinResponse(mesh){
 if(!mesh.isMesh)return
 const material=mesh.material
 const skin=!!mesh.geometry.getAttribute('_scatter')
 if(material.name==='Corneal lens'){
   // Softbox reflection is evaluated per fragment on the outer eye surface.
   material.customProgramCacheKey=()=>'softbox-1'
   material.onBeforeCompile=shader=>{
     shader.fragmentShader=shader.fragmentShader.replace('#include <opaque_fragment>',`
       vec3 reflection=reflect(-normalize(vViewPosition),normal);
       vec2 glint=(reflection.xy-vec2(-.281,.359))/vec2(.104,.092);
       float sparkle=1.-smoothstep(.76,1.15,length(glint));
       diffuseColor.a+=sparkle*.82;
       outgoingLight+=sparkle*vec3(2.8,2.7,2.6);
       #include <opaque_fragment>
     `)
   }
   return
 }
 const anatomy=/^Dermis/.test(material.name)
 const enamel=/^Enamel/.test(material.name)
 // Keep the existing tangent-space maps. Remove subpixel thread detail
 // before it aliases and exclude the neck at the top of each shirt.
 if(material.normalMap&&(/Everyday$/.test(material.name)||material.name==='Weave')){
   const fabric=mesh.geometry
   fabric.computeBoundingBox()
   const top=fabric.boundingBox.max.y
   material.customProgramCacheKey=()=>'family-knit-1'
   material.onBeforeCompile=shader=>{
     shader.uniforms.garmentHeight={value:top}
     shader.vertexShader='uniform float garmentHeight; varying float vSleeve;\n'+shader.vertexShader.replace('#include <begin_vertex>',
       '#include <begin_vertex>\n vSleeve=1.-smoothstep(.84,.94,position.y/garmentHeight);')
     shader.fragmentShader='varying float vSleeve;\n'+shader.fragmentShader.replace('#include <normal_fragment_maps>',`
     #include <normal_fragment_maps>
     #if defined(USE_NORMALMAP_TANGENTSPACE) && defined(USE_TANGENT)
       vec2 uvK=vNormalMapUv*vec2(628.,775.);
       float visible=1.-smoothstep(.19,.565,max(fwidth(uvK.x),fwidth(uvK.y)));
       vec2 spin=6.2831853*uvK;
       vec2 thread=sin(spin+.49*sin(spin.yx))*(.76+.24*cos(spin.yx));
       normal=normalize(normal+.094*visible*vSleeve*(tbn[0]*thread.x+tbn[1]*thread.y));
     #endif
     `)
   }
   return
 }
 if(!skin&&!enamel)return
 const original='reflectedLight.directDiffuse += irradiance * BRDF_Lambert( material.diffuseColor );'
 const diffuse=skin?`
    vec3 meanN=vSkinTransport.xyz;
    float tissue=vSkinTransport.w;
    float mu=dot(meanN,directLight.direction);
    // Smooth the horizon where light from nearby surface patches reaches
    // the viewing point. Larger red transport than green or blue.
    float spread=clamp(1.0-dot(meanN,meanN),0.,.5);
    vec3 s2=vec3(.063,.028,.014)+spread*vec3(.47,.26,.19);
    vec3 lit=.5*(vec3(mu)+sqrt(vec3(mu*mu)+s2));
    vec3 amount=vec3(.65,.416,.248)*smoothstep(0.,.155,tissue);
    vec3 result=mix(vec3(dotNL),lit,amount);
    float through=max(0.,-mu);
    float transmitted=(.085+.40*through)*through*pow(tissue,1.34);
    result+=vec3(.839,.222,.117)*transmitted;
    reflectedLight.directDiffuse+=directLight.color*result*BRDF_Lambert(material.diffuseColor);
 `:`
    float backing=clamp(.5-.5*dot(geometryNormal,directLight.direction),0.,1.);
    reflectedLight.directDiffuse += directLight.color*(vec3(dotNL)+vec3(.053,.047,.039)*backing)*BRDF_Lambert(material.diffuseColor);
 `
 const program=ShaderChunk.lights_physical_pars_fragment
 if(!program.includes(original))throw new Error('Unsupported lighting library')
 material.customProgramCacheKey=()=>anatomy?'anatomical-base-1':skin?'family-dermis-1':'family-enamel-1'
 material.onBeforeCompile=shader=>{
   if(skin){
     shader.vertexShader='attribute vec4 _scatter; varying vec4 vSkinTransport;\n'+shader.vertexShader.replace('#include <begin_vertex>',
      '#include <begin_vertex>\n vSkinTransport=vec4(normalMatrix*_scatter.xyz,_scatter.w);')
     shader.fragmentShader='varying vec4 vSkinTransport;\n'+shader.fragmentShader
   }
   if(anatomy){
     shader.vertexShader='varying vec3 vSkinPoint;\n'+shader.vertexShader.replace('#include <begin_vertex>',
       '#include <begin_vertex>\n vSkinPoint=position;')
     shader.fragmentShader=`
       varying vec3 vSkinPoint;
       float pigment(vec3 v){
          v=fract(v*vec3(.1031,.1030,.0973));
          v+=dot(v,v.yxz+33.33);
          return fract((v.x+v.y)*v.z);
       }
       float dermis(vec3 v){
          vec3 a=floor(v),b=smoothstep(vec3(0),vec3(1),fract(v));
          vec3 u=vec3(1,0,0),w=vec3(0,1,0),z=vec3(0,0,1);
          return mix(mix(mix(pigment(a),pigment(a+u),b.x),
                         mix(pigment(a+w),pigment(a+u+w),b.x),b.y),
                     mix(mix(pigment(a+z),pigment(a+u+z),b.x),
                         mix(pigment(a+w+z),pigment(a+u+w+z),b.x),b.y),b.z);
       }
     `+shader.fragmentShader
     shader.fragmentShader=shader.fragmentShader.replace('#include <normal_fragment_maps>',`
       #include <normal_fragment_maps>
       vec3 porePos=vSkinPoint*2230.;
       float filtered=1.-smoothstep(.64,2.2,length(fwidth(porePos)));
       float pore=dermis(porePos);
       float fine=dermis(porePos*.35);
       vec3 perturb=vec3(pore-dermis(porePos+vec3(.41,0,0)),
                         pore-dermis(porePos+vec3(0,.41,0)),
                         pore-dermis(porePos+vec3(0,0,.41)));
       normal=normalize(normal+mat3(viewMatrix)*perturb*.21*filtered);
       float spot=smoothstep(.79,.966,fine);
       diffuseColor.rgb*=1.+.089*(fine-.5)-vec3(.206,.296,.301)*spot;
       roughnessFactor=clamp(roughnessFactor+.12*(pore-.5)*filtered+.05*(fine-.5)
                            -.135*max(0.,vSkinTransport.w-.25),.32,.68);
     `)
   }
   shader.fragmentShader=shader.fragmentShader.replace('#include <lights_physical_pars_fragment>',program.replace(original,diffuse))
 }
}
