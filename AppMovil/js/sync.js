// ---- Sincronización con el API. Idempotente, con backoff y validación de la respuesta. ----
const SYNC_INFLIGHT=new Set();   // evita dos envíos simultáneos del mismo registro
let SYNC_RUNNING=false;          // evita dos lotes simultáneos
const RETRY_BASE_MS=30000, RETRY_MAX_MS=60*60*1000, SEND_TIMEOUT_MS=20000;
const backoffMs=attempts=>Math.min(RETRY_MAX_MS,RETRY_BASE_MS*2**Math.max(0,attempts-1));
function fetchWithTimeout(url,opts={},ms=SEND_TIMEOUT_MS){
  const ctrl=new AbortController(), timer=setTimeout(()=>ctrl.abort(),ms);
  return fetch(url,{...opts,signal:ctrl.signal,cache:'no-store',credentials:'omit'})
    .catch(err=>{if(err.name==='AbortError')throw new Error('Tiempo de espera agotado: el servidor no respondió.');throw err})
    .finally(()=>clearTimeout(timer));
}
function httpMessage(status){
  if(status===401||status===403) return `El servidor rechazó el token o no tienes permiso (HTTP ${status}). Revisa el token en Configuración.`;
  if(status===400||status===422) return `El servidor rechazó los datos del registro (HTTP ${status}). Avisa al administrador.`;
  if(status===413) return 'El registro es demasiado grande para el servidor (HTTP 413).';
  if(status===429) return 'Demasiados envíos seguidos. Se reintentará más tarde (HTTP 429).';
  return `Servidor no disponible o con error (HTTP ${status}). Se reintentará más tarde.`;
}
const friendlyError=err=>err?.name==='TypeError'?'No se pudo conectar con el servidor (red, URL o CORS).':String(err?.message||err);
// Envía un registro. Solo queda "synced" si el servidor confirma este mismo clientRecordId.
async function sendRecord(rec){
  const endpoint=currentEndpoint();
  if(!endpoint) throw new Error('API no configurada');
  if(!navigator.onLine||$('#sim')?.checked) throw new Error('Sin conexión a internet');
  if(SYNC_INFLIGHT.has(rec.id)) throw new Error('Este registro ya se está enviando.');
  SYNC_INFLIGHT.add(rec.id);
  try{
    const current=(await idbGet('records',rec.id))||rec;
    if(current.syncStatus==='synced') return current;
    await idbPut('records',{...current,syncStatus:'sending',lastError:null,updatedAt:new Date().toISOString()});
    const headers={'Content-Type':'application/json','Accept':'application/json','Idempotency-Key':current.clientRecordId};
    const token=getToken(); if(token) headers.Authorization='Bearer '+token;
    const body=JSON.stringify({clientRecordId:current.clientRecordId,schemaVersion:current.schemaVersion,usuario:current.usuario,registradoPor:current.registradoPor,fecha:current.fecha,createdAt:current.createdAt,datos:current.datos});
    const res=await fetchWithTimeout(endpoint,{method:'POST',headers,body});
    const text=await res.text();
    if(!res.ok) throw new Error(httpMessage(res.status));
    let json=null; try{json=JSON.parse(text)}catch(e){}
    if(!json||json.received!==true||json.clientRecordId!==current.clientRecordId)
      throw new Error('Respuesta inválida del servidor: no confirma la recepción de este registro.');
    const now=new Date().toISOString();
    const synced={...current,syncStatus:'synced',serverId:json.id||null,serverReceivedAt:json.receivedAt||null,lastSyncAt:now,syncAttempts:(current.syncAttempts||0)+1,lastError:null,nextRetryAt:null,updatedAt:now};
    await idbPut('records',synced);
    return synced;
  }catch(err){
    const msg=friendlyError(err);
    const current=(await idbGet('records',rec.id))||rec;
    const attempts=(current.syncAttempts||0)+1;
    await idbPut('records',{...current,syncStatus:'error',syncAttempts:attempts,lastError:msg,nextRetryAt:new Date(Date.now()+backoffMs(attempts)).toISOString(),updatedAt:new Date().toISOString()});
    throw new Error(msg);
  }finally{SYNC_INFLIGHT.delete(rec.id)}
}
// opts.automatic = true respeta el backoff; el botón manual reintenta todo lo pendiente.
async function syncAll(opts={}){
  if(!currentEndpoint()) return apiStatus('API no configurada. Todos los registros permanecen guardados en este dispositivo.','idle');
  if(!navigator.onLine||$('#sim')?.checked) return apiStatus('Sin conexión. Los registros permanecen pendientes y se reintentarán al recuperar la red.','off');
  if(SYNC_RUNNING) return;
  SYNC_RUNNING=true;
  let ok=0,fail=0,waiting=0;
  try{
    const now=Date.now();
    const all=(await idbAll('records')).filter(r=>r.userId===userId()&&r.syncStatus!=='synced'&&r.syncStatus!=='sending')
      .sort((a,b)=>a.createdAt.localeCompare(b.createdAt));
    for(const rec of all){
      if(opts.automatic&&rec.nextRetryAt&&Date.parse(rec.nextRetryAt)>now){waiting++;continue}
      try{await sendRecord(rec);ok++}catch(e){fail++;console.warn('Error de sincronización',rec.id,e.message)}
    }
    apiStatus(`Sincronización terminada: ${ok} enviado(s), ${fail} con error${waiting?`, ${waiting} en espera de reintento`:''}. Los registros con error siguen guardados.`,fail?'err':'ok');
  }finally{SYNC_RUNNING=false;await renderRecords()}
}
// Al arrancar no puede haber envíos en curso: los que quedaron en "sending" (cierre inesperado) vuelven a pendientes.
async function recoverStuck(){
  for(const r of await idbAll('records')) if(r.syncStatus==='sending') await idbPut('records',{...r,syncStatus:'pending',updatedAt:new Date().toISOString()});
}
