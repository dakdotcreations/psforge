function check(value,message){if(!value) throw Error(message)}
function number(v){
  check(String(v).trim() && Number.isFinite(+v) && +v>=0,'Enter a non-negative number.')
  return +v
}
function calculate(rates,x){
  const h=number(x.height), l=number(x.length), q=number(x.qty)
  check(h*l*q>0 && Number.isInteger(q),'Use positive dimensions and whole quantities.')
  const bands=rates.filter(r=>r.family===x.family && h>=r.lowH && h<=r.highH && l>=r.lowL && l<=r.highL)
  const r=x.code?bands.find(b=>b.code===x.code):bands[0]
  check(r,'Adjust measurements to fit the selected class or define a matching band.')
  const unit=x.unit||r.unit
  const units=q*(unit==='Piece'?1:unit==='Metre'?l:l*h)
  const result={...x,code:r.code,unit,units,band:{...r}}
  check(x.fabrication||x.spraying,'Select at least one service.')
  for(const k of ['fabrication','spraying']){
    const rate=x[k+'Rate']===''?r[k]:number(x[k+'Rate'])
    if(x[k] && rate!==r[k]) check(x.reason.trim(),'Explain the price change.')
    result[k+'Rate']=rate
    result[k]=x[k]?Math.round(units*rate):0
  }
  check(result.fabrication+result.spraying>0,'Enter a labour charge.')
  return result
}
const sum=a=>a.reduce((s,n)=>s+n,0)
function quote(p){
  const cost=sum(p.items.map(i=>i.fabrication+i.spraying))+p.materials+p.transport+p.installation+p.overhead
  check(p.margin<100,'Margin must be below 100%.')
  return Math.round(cost/(1-p.margin/100))
}
function split(total,parts){
  check(sum(parts.map(a=>number(a.amount)))===total,'Shares must equal the full service amount.')
  return parts.filter(a=>a.amount>0)
}
if(typeof module!=='undefined') module.exports={calculate,quote,split}
