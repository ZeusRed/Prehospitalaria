const $=s=>document.querySelector(s),$$=s=>[...document.querySelectorAll(s)];

// ---- Configuración de sincronización. No contiene datos clínicos. ----
const CFG_ENDPOINT_KEY='pre_endpoint', CFG_TOKEN_KEY='pre_token';
const API_POST_PATH='/api/v1/atenciones', API_HEALTH_PATH='/api/v1/health';
const isLocalHost=h=>h==='localhost'||h==='127.0.0.1'||h==='[::1]';
// Acepta URL base o URL completa (…/api/v1/atenciones) y devuelve siempre la URL base normalizada.
function normalizeBase(raw){
  const v=String(raw||'').trim();
  if(!v) return {ok:false,error:'Escribe la URL del servidor.'};
  let u;
  try{u=new URL(v)}catch(e){return {ok:false,error:'La URL no es válida. Ejemplo: https://tu-api.onrender.com'}}
  if(!(u.protocol==='https:'||(u.protocol==='http:'&&isLocalHost(u.hostname))))
    return {ok:false,error:'Usa HTTPS. HTTP solo se permite en localhost para desarrollo.'};
  if(u.username||u.password) return {ok:false,error:'La URL no debe incluir usuario ni contraseña.'};
  if(u.search||u.hash) return {ok:false,error:'Quita los parámetros (?) y fragmentos (#) de la URL.'};
  const path=u.pathname.replace(/\/+$/,'').replace(/\/api(\/v1)?(\/atenciones)?$/,'');
  return {ok:true,base:u.origin+path};
}
const getBase=()=>{try{return localStorage.getItem(CFG_ENDPOINT_KEY)||''}catch(e){return''}};
const getToken=()=>{try{return localStorage.getItem(CFG_TOKEN_KEY)||''}catch(e){return''}};
// Endpoint de envío completo, o cadena vacía si no hay API configurada.
const currentEndpoint=()=>{const b=getBase();return b?b+API_POST_PATH:''};
const apiStatus=(msg,state='idle')=>{const el=$('#apiStatus');if(!el)return;el.textContent=msg;el.dataset.state=state};
function saveConfig(){
  const n=normalizeBase($('#endpointUrl').value);
  if(!n.ok) return apiStatus(n.error,'err');
  const token=$('#apiToken').value.trim();
  try{
    localStorage.setItem(CFG_ENDPOINT_KEY,n.base);
    if(token) localStorage.setItem(CFG_TOKEN_KEY,token); else localStorage.removeItem(CFG_TOKEN_KEY);
  }catch(e){return apiStatus('No se pudo guardar la configuración en este navegador.','err')}
  $('#endpointUrl').value=n.base;
  apiStatus('Configuración guardada. Aún no se ha enviado ningún registro: pulsa “Probar conexión”.','idle');
}
// Prueba de conexión: solo consulta el endpoint de salud; nunca envía datos clínicos.
async function testConnection(){
  const n=normalizeBase($('#endpointUrl').value);
  if(!n.ok) return apiStatus(n.error,'err');
  if(!navigator.onLine||$('#sim')?.checked) return apiStatus('Sin conexión: el teléfono no tiene red en este momento.','off');
  apiStatus('Probando conexión… si el servidor estaba dormido puede tardar cerca de 1 minuto.','idle');
  try{
    const res=await fetchWithTimeout(n.base+API_HEALTH_PATH,{method:'GET',headers:{Accept:'application/json'}},60000);
    if(res.status>=500) return apiStatus(`Servidor no disponible (HTTP ${res.status}). Intenta de nuevo en unos minutos.`,'err');
    if(!res.ok) return apiStatus(`El servidor respondió HTTP ${res.status} en la ruta de salud. Revisa la URL.`,'err');
    const j=await res.json().catch(()=>null);
    if(!j||j.status!=='ok') return apiStatus('El servidor respondió, pero no parece ser la API de atenciones. Revisa la URL.','err');
    apiStatus(`Conectado a ${j.service||'la API'}${j.version?' · versión '+j.version:''}. Ya puedes sincronizar.`,'ok');
  }catch(e){
    apiStatus(e.name==='TypeError'
      ?'No se pudo conectar. Revisa la URL y que el servidor esté activo. Si la URL es correcta, puede ser un bloqueo CORS: el dominio de esta app debe estar en CORS_ORIGINS del servidor.'
      :e.message,'err');
  }
}
$('#saveEndpoint').onclick=saveConfig;
$('#testEndpoint').onclick=testConnection;
