const $=s=>document.querySelector(s), esc=s=>String(s??'').replaceAll('&','&amp;').replaceAll('<','&lt;').replaceAll('"','&quot;')
const call=(method,...args)=>window.HybridWebView.InvokeDotNet(method,args)
const uid=()=>crypto.randomUUID(), money=n=>n.toLocaleString('en-US')
const empty={rev:0,users:[],projects:[],clients:[],staff:[],payments:[],rates:[],company:'DotForge',contact:''}
let db,user,page='Overview',actions=[],busy=false,rows=[]
function btn(title,fn,active=false){
  const i=actions.push(fn)-1
  return '<button type="button" class="'+(active?'active':'')+'" data-i="'+i+'">'+esc(title)+'</button>'
}
function field(key,title,type='text',value='',required=true){
  let input=Array.isArray(type)?'<select name="'+key+'">'+type.map(o=>{
    let [v,t]=Array.isArray(o)?o:[o,o]
    return '<option value="'+esc(v)+'" '+(v===value?'selected':'')+'>'+esc(t)+'</option>'
  }).join('')+'</select>':'<input name="'+key+'" type="'+type+'" value="'+esc(value)+'" '+(type==='number'?'min="0" step="any"':'')+(required?' required':'')+'>'
  return '<label>'+esc(title)+input+'</label>'
}
const num=(k,t,v=0)=>field(k,t,'number',v), optional=(k,t,v='')=>field(k,t,'text',v,false)
function form(title,fields,fn){
  return '<form data-i="'+(actions.push(fn)-1)+'">'+fields+'<button>'+esc(title)+'</button></form>'
}
function table(head,data){
  return '<section><table><thead><tr>'+head.map(h=>'<th>'+esc(h)+'</th>').join('')+'</tr></thead><tbody>'+data.map(r=>'<tr>'+r.map(v=>'<td>'+(typeof v==='object'?v.html:typeof v==='number'?money(v):esc(v))+'</td>').join('')+'</tr>').join('')+'</tbody></table>'+(data.length?'':'No records yet.')+'</section>'
}
const box=s=>'<section>'+s+'</section>', heading=t=>'<h2>'+esc(t)+'</h2>'
const choices=a=>a.map(x=>[x.id,x.name]), get=(a,id)=>a.find(x=>x.id===id)
const admin=()=>user?.role==='Administrator', write=()=>admin()||user?.role==='Operator'
const go=(p,id='')=>{page=p;selected=id;render()}
let selected=''
async function run(fn,arg){
  if(busy)return
  busy=true
  const before=structuredClone(db)
  $('#msg').textContent=''
  try{
    await fn(arg)
    if(JSON.stringify(before)!==JSON.stringify(db)){
      db.rev++
      check(await call('Save',JSON.stringify(db),before.rev),'Workspace changed. Reopen the app.')
      render()
    }
  }catch(e){if(JSON.stringify(db)!==JSON.stringify(before)){db=before;render()}$('#msg').textContent=e.message||String(e)}
  finally{busy=false}
}
document.onclick=e=>{if(e.target.matches('button[data-i]'))run(actions[e.target.dataset.i])}
document.onsubmit=e=>{
  e.preventDefault()
  const x=Object.fromEntries(new FormData(e.target))
  for(const input of e.target.querySelectorAll('[type=number]'))if(x[input.name]!=='')x[input.name]=+input.value
  run(actions[e.target.dataset.i],x)
}
async function hash(password,salt){
  const enc=new TextEncoder()
  const key=await crypto.subtle.importKey('raw',enc.encode(password),'PBKDF2',false,['deriveBits'])
  const bits=await crypto.subtle.deriveBits({name:'PBKDF2',salt:enc.encode(salt),iterations:600000,hash:'SHA-256'},key,256)
  return btoa(String.fromCharCode(...new Uint8Array(bits)))
}
function account(create){
  return form(create?'Create account':'Sign in',field('name','Username')+field('pass','Password','password')+(create&&user?field('role','Access',['Operator','Viewer','Administrator']):''),async x=>{
    const found=db.users.find(u=>u.name===x.name)
    if(create){
      check(!found&&x.pass.length>=10,'Use a unique username and at least 10 password characters.')
      const id=uid()
      db.users.push({id,name:x.name,role:x.role||'Administrator',digest:await hash(x.pass,id)})
    }else{
      check(found&&found.digest===await hash(x.pass,found.id),'Incorrect login.')
      user=found;go('Overview')
    }
  })
}
const allWork=()=>db.projects.flatMap(p=>p.items.flatMap(i=>['fabrication','spraying'].flatMap(k=>(i[k+'Shares']||[]).map(a=>({...a,project:p.name,task:i.name,service:k,date:i[k+'Done']})))))
const paid=id=>sum(db.payments.filter(x=>x.owner===id).map(x=>x.amount))
const earned=id=>sum(allWork().filter(x=>x.id===id&&x.date).map(x=>x.amount))
function report(title,data){
  rows=[[db.company,db.contact],[title],...data]
  return box(heading(db.company)+esc(db.contact)+'<p>'+esc(title)+' · UGX</p>'+btn('Print / Save PDF',()=>window.print())+btn('Excel',async()=>{$('#msg').textContent='Saved '+await call('Excel',JSON.stringify(rows))}))+table(data[0],data.slice(1))
}
function payments(o,client){
  const kinds=client?['Receipt']:['Payment','Advance','Deduction']
  return (write()?form('Record',field('kind','Type',kinds)+num('amount','Amount')+field('note','Reference / reason'),x=>{
    check(x.amount>0,'Enter an amount.')
    db.payments.push({...x,id:uid(),owner:o.id,name:o.name,by:user.name,date:new Date().toISOString()})
  }):'')+table(['Date','Type','Amount','Reference',''],db.payments.filter(x=>x.owner===o.id).map(x=>[x.date.slice(0,10),x.kind,x.amount,x.note,{html:btn('Voucher',()=>go('Voucher',x.id))}]))
}
function rates(){
  const units=['Piece','Metre','Square metre']
  return '<p>First matching band in each family wins. Use the same code to revise future prices.</p>'+(admin()?form('Save rate',field('family','Product family')+field('code','Class code')+field('unit','Unit',units)+num('lowH','Min height')+num('highH','Max height',100)+num('lowL','Min length')+num('highL','Max length',100)+num('fabrication','Fabrication')+num('spraying','Spraying'),x=>{
    check(x.lowH<=x.highH&&x.lowL<=x.highL,'Invalid band limits.')
    const old=db.rates.find(r=>r.code===x.code)
    if(old)Object.assign(old,x)
    else db.rates.push({...x,id:uid()})
  }):'')+table(['Family','Class','Unit','Height','Length','Fab','Spray'],db.rates.map(r=>[r.family,r.code,r.unit,r.lowH+' to '+r.highH,r.lowL+' to '+r.highL,r.fabrication,r.spraying]))
}
function itemForm(p){
  if(!db.rates.length)return box('Add a rate first.')
  return form('Add item',field('section','Section')+field('name','Description')+field('family','Family',[...new Set(db.rates.map(r=>r.family))])+num('qty','Quantity',1)+num('height','Height (m)',1)+num('length','Length (m)',1)+field('code','Class',[['','Automatic'],...db.rates.map(r=>r.code)])+field('unit','Pricing',[['','Default'],'Piece','Metre','Square metre'])+
    ['fabrication','spraying'].map(k=>field(k,k,[['yes','Include'],['','Skip']])+field(k+'Rate','Override '+k,'number','',false)).join('')+optional('reason','Override reason'),x=>{
      p.items.push({...calculate(db.rates,x),id:uid(),by:user.name})
    })
}
function service(p,i,k){
  if(!i[k])return ''
  const parts=i[k+'Shares']||[], done=i[k+'Done']
  let s='<b>'+k+' · '+money(i[k])+'</b> '+parts.map(a=>esc(get(db.staff,a.id).name)+' '+money(a.amount)).join(', ')
  if(done)return box(s+' · Completed '+done.slice(0,10))
  if(write()&&p.status!=='Cancelled'&&db.staff.length){
    s+=form('Assign shares',db.staff.map(a=>num(a.id,a.name,parts.find(v=>v.id===a.id)?.amount||0)).join(''),x=>{
      i[k+'Shares']=split(i[k],db.staff.map(a=>({id:a.id,amount:x[a.id]})))
    })
    if(parts.length&&p.status==='In progress')s+=btn('Complete '+k,()=>{i[k+'Done']=new Date().toISOString()})
  }
  return box(s)
}
function project(p){
  const draft=write()&&p.status==='Draft'
  let html=heading(p.name)+esc(get(db.clients,p.client).name)+' · '+p.status+' · '+p.date+'<p>'+btn('Customer quotation',()=>go('Quotation',p.id))+btn('Internal costing',()=>go('Costing',p.id))
  const next={'Draft':'Approved','Approved':'In progress','In progress':'Completed'}[p.status]
  if(write()&&next){
    html+=btn('Move to '+next,()=>{
      check(p.items.length,'Add work first.')
      if(next==='Completed')check(p.items.every(i=>(!i.fabrication||i.fabricationDone)&&(!i.spraying||i.sprayingDone)),'Complete all services first.')
      p.status=next
    })
    if(p.status!=='In progress')html+=btn('Cancel project',()=>{p.status='Cancelled'})
  }
  html+=box('Quotation · UGX <strong>'+money(quote(p))+'</strong> Balance '+money(quote(p)-paid(p.id)))
  if(draft)html+=form('Update costs',['materials','transport','installation','overhead','margin'].map(k=>num(k,k==='margin'?'Profit margin %':k,p[k])).join(''),x=>{quote({...p,...x});Object.assign(p,x)})+itemForm(p)
  for(const i of p.items){
    html+=heading(i.section+' / '+i.name)+'Class '+esc(i.code)+' · '+i.qty+' × '+i.height+' m × '+i.length+' m · '+esc(i.unit)+' '+esc(i.reason)
    if(draft)html+=btn('Remove',()=>{p.items=p.items.filter(a=>a!==i)})
    html+=service(p,i,'fabrication')+service(p,i,'spraying')
  }
  return html+heading('Client receipts')+payments(p,true)
}
function screen(){
  const p=get(db.projects,selected), a=get(db.staff,selected)
  switch(page){
    case 'Company':return form('Save company',field('company','Business name','text',db.company)+optional('contact','Address and contacts',db.contact),x=>Object.assign(db,x))+account(true)+table(['User','Role'],db.users.map(u=>[u.name,u.role]))
    case 'Rates':return rates()
    case 'Clients':
    case 'Employees':{
      const staff=page==='Employees', list=staff?db.staff:db.clients
      return (write()?form('Add',field('name','Name')+optional('phone','Contact'),x=>list.push({...x,id:uid()})):'')+table(['Name','Contact',staff?'Balance':'Projects',''],list.map(x=>[x.name,x.phone,staff?earned(x.id)-paid(x.id):db.projects.filter(j=>j.client===x.id).length,{html:staff?btn('Statement',()=>go('Statement',x.id)):''}]))
    }
    case 'Statement':return report(a.name+' · Statement',[
      ['Date','Project / reference','Work','Credit','Debit'],
      ...allWork().filter(x=>x.id===a.id&&x.date).map(x=>[x.date.slice(0,10),x.project,x.task+' / '+x.service,x.amount,0]),
      ...db.payments.filter(x=>x.owner===a.id).map(x=>[x.date.slice(0,10),x.note,x.kind,0,x.amount]),
      ['Balance','','',earned(a.id)-paid(a.id),'']
    ])+'<div class="hide">'+payments(a,false)+'</div>'
    case 'Voucher':{
      const t=get(db.payments,selected)
      return report(t.kind+' voucher',[['Field','Details'],['Number',t.id],['Date',t.date],['Project / employee',t.name],['Amount',t.amount],['Reference',t.note],['Recorded by',t.by],['Signature','________________']])
    }
    case 'Project':return project(p)
    case 'Quotation':
    case 'Costing':{
      const internal=page==='Costing'
      const data=internal?[['Section','Item','Class','Quantity','Fabrication','Spraying','Override'],...p.items.map(i=>[i.section,i.name,i.code,i.qty,i.fabrication,i.spraying,i.reason]),...['materials','transport','installation','overhead','margin'].map(k=>[k==='margin'?'Margin %':k,p[k]])]:[['Section','Description','Quantity','Height (m)','Length (m)'],...p.items.map(i=>[i.section,i.name,i.qty,i.height,i.length])]
      return report(page+' · '+get(db.clients,p.client).name+' / '+p.name+' / '+p.date,[...data,['Total',quote(p)]])
    }
    default:{
      const active=db.projects.filter(j=>j.status!=='Cancelled')
      let html=page==='Overview'?'<div class="row">'+[['Projects',active.length],['Quoted UGX',sum(active.map(quote))],['Staff due',sum(db.staff.map(s=>Math.max(0,earned(s.id)-paid(s.id))))]].map(([t,n])=>box(t+'<strong>'+money(n)+'</strong>')).join('')+'</div>':write()?(db.clients.length?form('New project',field('name','Project name')+field('client','Client',choices(db.clients))+field('date','Date','date',new Date().toISOString().slice(0,10)),x=>db.projects.push({...x,id:uid(),status:'Draft',items:[],materials:0,transport:0,installation:0,overhead:0,margin:0})):box('Register a client first.')):''
      return html+table(['Project','Client','Stage','Total','Received',''],db.projects.map(j=>[j.name,get(db.clients,j.client).name,j.status,quote(j),paid(j.id),{html:btn('Open',()=>go('Project',j.id))}]))
    }
  }
}
function render(){
  actions=[]
  $('aside').innerHTML='<h2>DotForge</h2>'+esc(db.company)+'<hr>'+(user?['Overview','Projects','Clients','Employees','Rates',...(admin()?['Company']:[])].map(t=>btn(t,()=>go(t),page===t)).join('')+btn('Sign out',()=>{user=null;render()}):'')
  $('article').innerHTML=user?'<h1>'+page+'</h1>'+screen():heading(db.users.length?'Welcome back':'Set up your administrator')+account(!db.users.length)
}
call('Load').then(json=>{db={...empty,...JSON.parse(json)};render()}).catch(e=>$('#msg').textContent=String(e))
