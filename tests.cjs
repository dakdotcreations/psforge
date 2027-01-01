const {test}=require('node:test')
const assert=require('node:assert/strict')
const {calculate,quote,split}=require('./Resources/Raw/wwwroot/rules')
const rate={family:'Screen',code:'X',lowH:1,highH:3,lowL:1,highL:5,fabrication:6000,spraying:4000,unit:'Square metre'}
const calc=x=>calculate([rate],{family:'Screen',height:2.45,length:4.2,qty:1,fabrication:true,spraying:true,fabricationRate:'',sprayingRate:'',reason:'',...x})
test('Area and quantity',()=>assert.equal(calc({qty:2}).fabrication,123480))
test('Metres',()=>assert.equal(calc({unit:'Metre'}).spraying,16800))
test('Pieces and independent services',()=>assert.equal(calc({unit:'Piece',spraying:false}).spraying,0))
test('Manual band rejection',()=>assert.throws(()=>calc({height:4,code:'X'})))
test('Override requires reason',()=>assert.throws(()=>calc({sprayingRate:5000})))
test('Original rate survives',()=>assert.equal(calc({sprayingRate:5000,reason:'Access'}).band.spraying,4000))
test('Shares must balance',()=>assert.throws(()=>split(500,[{amount:450}])))
test('Gross margin',()=>assert.equal(quote({items:[calc({})],materials:1000,transport:100,installation:0,overhead:4000,margin:10}),120000))
test('Offline workspace lifecycle with stubbed MAUI bridge',async()=>{
  const vm=require('node:vm'),fs=require('node:fs')
  const dom={}
  let store='{}'
  const ctx=vm.createContext({crypto,TextEncoder,btoa,structuredClone,document:{querySelector:s=>dom[s]??={}},window:{HybridWebView:{InvokeDotNet:async(m,args)=>{
    if(m==='Load')return store
    assert.equal(JSON.parse(store).rev||0,args[1])
    store=args[0];return true
  }}}})
  const exec=s=>vm.runInContext(s,ctx)
  for(const file of ['rules','app'])exec(fs.readFileSync('Resources/Raw/wwwroot/'+file+'.js','utf8'))
  await new Promise(r=>setImmediate(r))
  async function hit(label,x={}){
    const html=dom.article.innerHTML+dom.aside.innerHTML
    const id=[...html.matchAll(/data-i="(\d+)"[^>]*>([^<]*)/g)].find(m=>m[2]===label)?.[1]??
      html.split('<button>'+label+'</button>')[0].split('<form data-i="').pop().split('"')[0]
    await exec('run(actions['+Number(id)+'],'+JSON.stringify(x)+')')
    assert.equal(dom['#msg'].textContent,'')
  }
  for(const label of ['Create account','Sign in'])await hit(label,{name:'demo',pass:'test account'})
  for(const label of ['Clients','Employees']){await hit(label);await hit('Add',{name:label})}
  await hit('Rates');await hit('Save rate',rate)
  await hit('Projects');await hit('New project',{client:exec('db.clients[0].id'),name:'Project 1'})
  await hit('Open');await hit('Add item',{name:'Door',family:'Screen',height:1,length:1,qty:1,fabrication:true,fabricationRate:'',sprayingRate:''})
  await hit('Move to Approved');await hit('Move to In progress')
  const id=exec('db.staff[0].id')
  await hit('Assign shares',{[id]:6000})
  assert.equal(exec('earned(db.staff[0].id)'),0)
  await hit('Complete fabrication');await hit('Move to Completed')
  await hit('Employees');await hit('Statement')
  await hit('Record',{amount:2500,kind:'Payment',note:'cash'})
  assert.match(dom.article.innerHTML,/3,500/)
  await hit('Voucher');assert.match(dom.article.innerHTML,/Payment voucher/)
})
