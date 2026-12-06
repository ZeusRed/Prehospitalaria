const DB_NAME='prehospitalaria_local',DB_VERSION=1;
let db;
const openDB=()=>new Promise((resolve,reject)=>{const req=indexedDB.open(DB_NAME,DB_VERSION);req.onupgradeneeded=()=>{const d=req.result;if(!d.objectStoreNames.contains('records')){const st=d.createObjectStore('records',{keyPath:'id'});st.createIndex('userId','userId',{unique:false});st.createIndex('syncStatus','syncStatus',{unique:false});st.createIndex('createdAt','createdAt',{unique:false})}if(!d.objectStoreNames.contains('drafts'))d.createObjectStore('drafts',{keyPath:'userId'})};req.onsuccess=()=>resolve(req.result);req.onerror=()=>reject(req.error)});
const store=(name,mode='readonly')=>db.transaction(name,mode).objectStore(name);
const idbGet=(name,key)=>new Promise((res,rej)=>{const r=store(name).get(key);r.onsuccess=()=>res(r.result);r.onerror=()=>rej(r.error)});
const idbPut=(name,value)=>new Promise((res,rej)=>{const tx=db.transaction(name,'readwrite');tx.objectStore(name).put(value);tx.oncomplete=()=>res(true);tx.onerror=()=>rej(tx.error)});
const idbAll=name=>new Promise((res,rej)=>{const r=store(name).getAll();r.onsuccess=()=>res(r.result||[]);r.onerror=()=>rej(r.error)});
const idbDelete=(name,key)=>new Promise((res,rej)=>{const tx=db.transaction(name,'readwrite');tx.objectStore(name).delete(key);tx.oncomplete=()=>res(true);tx.onerror=()=>rej(tx.error)});
