import https from 'node:https';
import { readFileSync } from 'node:fs';
const base = new URL('https://localhost:5011');
const ca = readFileSync(new URL('../local-data/https.pem', import.meta.url));
const password = JSON.parse(readFileSync(new URL('../local-data/auth-dev.json', import.meta.url), 'utf8')).password;
let cookies = new Map();
async function request(path, method = 'GET', body, token) {
  const data = body === undefined ? undefined : JSON.stringify(body);
  return new Promise((resolve, reject) => {
    const req = https.request(new URL(path, base), { method, ca, headers: { Cookie: [...cookies].map(([k,v]) => k + '=' + v).join('; '), Accept: 'application/json', ...(data ? { 'Content-Type':'application/json','Content-Length':Buffer.byteLength(data) } : {}), ...(token ? { 'X-CSRF-TOKEN':token } : {}) } }, response => {
      for (const cookie of response.headers['set-cookie'] ?? []) { const pair = cookie.split(';')[0]; const index = pair.indexOf('='); cookies.set(pair.slice(0,index), pair.slice(index+1)); }
      let result = ''; response.on('data', chunk => result += chunk); response.on('end', () => resolve({ status: response.statusCode, body: result ? JSON.parse(result) : null }));
    }); req.on('error', reject); if(data)req.write(data); req.end();
  });
}
async function post(path, body) { const csrf = await request('/api/auth/csrf'); return request(path,'POST',body,csrf.body.token); }
async function login(email) { cookies = new Map(); if ((await post('/api/auth/login',{email,password})).status !== 200) throw new Error('Login fictício Dev não confirmado; senha não foi redefinida.'); }
await login('admin@example.test');
let versions = [];
for(let page=0;page<100;page++){ const result=await request('/api/admin/native-forms?page='+page); if(result.status!==200)throw new Error('Consulta Dev indisponível.');versions.push(...result.body.items);if(!result.body.hasMore)break; }
const dimensions = Array.from({length:5},(_,i)=>({key:'demo-d'+i,name:'Dimensão sintética '+(i+1)}));
const pillars=['fe','forma','forca','mudanca'];
const options=Array.from({length:5},(_,i)=>({id:'v'+i,label:'Resposta sintética '+i,value:i}));
const common = {activityId:'DEMO_NATIVE_EXERCISE_20261213',kind:'common',content:{title:'DEMONSTRAÇÃO SINTÉTICA — editor de formulários',description:'Rascunho fictício para explorar os seis tipos. Não é conteúdo oficial e não pode ser publicado neste Dev.',synthetic:true,dimensions:[],feedbacks:[],questions:['short','long','single','multiple','boolean','scale'].map((type,i)=>({id:'demo-q'+i,title:'Pergunta sintética '+(i+1),type,required:true,options:['single','multiple'].includes(type)?options.slice(0,2):[],min:type==='scale'?0:null,max:type==='scale'?10:null,weight:1,reverse:false}))}};
const threefm={activityId:'DEMO_NATIVE_THREEFM_20261213',kind:'threefm',content:{title:'DEMONSTRAÇÃO SINTÉTICA — 3FM em rascunho',description:'Quarenta questões fictícias para testar editor e simulação. Dimensões e vínculos arbitrários de demonstração; sem instrumento oficial, homologação ou pontos.',synthetic:true,dimensions,feedbacks:[],questions:Array.from({length:40},(_,i)=>({id:'demo-q'+i,title:'Questão exclusivamente sintética '+(i+1),type:'single',required:true,options,dimension:dimensions[i%5].key,pillar:pillars[i%4],weight:1,reverse:false}))}};
for(const input of [common,threefm]){
  if(versions.some(x=>x.activityId===input.activityId)){console.log('PRESERVADO: rascunho de demonstração existente.');continue;}
  const created=await post('/api/admin/native-forms',input);if(created.status!==201)throw new Error('Criação do rascunho sintético não confirmada.');
  if(input.kind==='threefm'){
    const simulation=await post('/api/admin/native-forms/'+created.body.id+'/simulate',{revision:created.body.revision,answers:Object.fromEntries(input.content.questions.map(q=>[q.id,['v4']]))});
    if(simulation.status!==200 || simulation.body.result.general.percent!==100)throw new Error('Simulação sintética não confirmada.');
  }
  console.log('PASSOU: rascunho sintético criado; sem publicação, resposta oficial ou pontos.');
}
await post('/api/auth/logout',{});
await login('aluno.a@example.test');
if((await request('/api/student/entry')).status!==200 || (await request('/api/student/native-forms')).status!==200)throw new Error('Consulta de aluno Dev não confirmada.');
await post('/api/auth/logout',{});
console.log('PASSOU: admin e aluno fictícios Dev autenticados; senhas existentes preservadas.');
