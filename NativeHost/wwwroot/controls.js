// Keep the real select as the data/keyboard control. Draw the menu in the same
// CSS coordinate space as the field, outside any scrolling/animated drawer.
(()=>{
 let field,menu,index,frame,typed="",timer
 const close=()=>{
   cancelAnimationFrame(frame)
   if(field){field.removeAttribute("aria-controls");field.removeAttribute("aria-activedescendant");field.setAttribute("aria-expanded","false")}
   menu?.remove(); field=menu=null;typed=""
 }
 function place(){
   if(!field?.isConnected||!field.getClientRects().length){close();return}
   const box=field.getBoundingClientRect(), view=window.visualViewport
   const left=view?.offsetLeft||0, top=view?.offsetTop||0
   const w=view?.width||innerWidth, h=view?.height||innerHeight
   const clip=field.closest(".scroll")?.getBoundingClientRect()
   if(box.bottom<(clip?.top??top)||box.top>(clip?.bottom??top+h)){close();return}
   const below=top+h-box.bottom-12,above=box.top-top-12
   const up=below<Math.min(menu.scrollHeight+2,280)&&above>below
   const width=Math.min(w-16,box.width)
   Object.assign(menu.style,{
     width:width+"px",left:Math.max(left+8,Math.min(box.left,left+w-width-8))+"px",
     maxHeight:Math.max(38,Math.min(280,up?above:below))+"px"
   })
   menu.style.top=(up?box.top-4-menu.offsetHeight:box.bottom+4)+"px"
   menu.style.transformOrigin=up?"bottom":"top"
 }
 function move(i){
   if(!menu||!field.options[i]||field.options[i].disabled)return
   index=i
   for(const row of menu.children)row.classList.toggle("cursor",row.id==="choice-"+i)
   field.setAttribute("aria-activedescendant","choice-"+i)
   const row=menu.children[i]
   if(row.offsetTop<menu.scrollTop)menu.scrollTop=row.offsetTop
   else if(row.offsetTop+row.offsetHeight>menu.scrollTop+menu.clientHeight)menu.scrollTop=row.offsetTop+row.offsetHeight-menu.clientHeight
 }
 function choose(i){
   if(!field||field.options[i]?.disabled)return
   const select=field
   select.selectedIndex=i
   close()
   select.dispatchEvent(new Event("input",{bubbles:true}))
   select.dispatchEvent(new Event("change",{bubbles:true}))
   select.focus({preventScroll:true})
 }
 function open(select){
   if(field===select){close();return}
   close()
   if(select.disabled||!select.options.length)return
   field=select
   select.focus({preventScroll:true})
   menu=document.createElement("div")
   menu.id="choice-list";menu.className="flyout";menu.setAttribute("role","listbox")
   select.setAttribute("aria-expanded","true");select.setAttribute("aria-controls",menu.id)
   for(const option of select.options){
     const row=document.createElement("div")
     row.id="choice-"+option.index;row.textContent=option.label
     row.setAttribute("role","option");row.setAttribute("aria-selected",String(option.selected))
     row.setAttribute("aria-disabled",String(option.disabled))
     row.onclick=()=>choose(option.index)
     menu.append(row)
   }
   document.querySelector(".app").append(menu)
   place()
   if(!menu)return
   index=select.selectedIndex;move(index)
   let start=performance.now()
   function settle(){if(menu){place();if(performance.now()-start<360)frame=requestAnimationFrame(settle)}}
   frame=requestAnimationFrame(settle)
 }
 const single=t=>t instanceof HTMLSelectElement&&!t.multiple&&t.size<=1
 document.addEventListener("pointerdown",e=>{
   if(menu?.contains(e.target))return
   if(single(e.target)&&e.button===0){e.preventDefault();open(e.target)}
   else close()
 },true)
 document.addEventListener("mousedown",e=>{if(single(e.target)||menu?.contains(e.target))e.preventDefault()},true)
 document.addEventListener("click",e=>{
   if(single(e.target)){e.preventDefault();if(e.detail===0&&!field)open(e.target)}
 },true)
 document.addEventListener("keydown",e=>{
   if(!field){
     if(single(e.target)&&["Enter"," ","ArrowDown","ArrowUp","F4"].includes(e.key)){
       e.preventDefault();e.stopPropagation();open(e.target)
     }
     if(e.key==="/"&&!e.target.matches("input,textarea,select")&&!document.querySelector(".drawer")){
       const search=document.querySelector(".navsearch input")
       if(search?.offsetWidth){e.preventDefault();search.focus()}
     }
     return
   }
   if(e.key==="Tab"){close();return}
   e.preventDefault();e.stopPropagation()
   if(e.key==="Escape"){close();return}
   if(e.key==="Enter"||e.key===" "){choose(index);return}
   if(["Home","End","ArrowDown","ArrowUp"].includes(e.key)){
     const step=["Home","ArrowDown"].includes(e.key)?1:-1
     let i=e.key==="Home"?0:e.key==="End"?field.length-1:index+step
     while(field.options[i]?.disabled)i+=step
     move(i)
   }else if(e.key.length===1){
     clearTimeout(timer);typed+=e.key.toLowerCase();timer=setTimeout(()=>typed="",600)
     move([...field.options].findIndex(o=>o.label.toLowerCase().startsWith(typed)&&!o.disabled))
   }
 },true)
 function reposition(e){if(menu&&e.target!==menu)place()}
 document.addEventListener("scroll",reposition,true)
 window.addEventListener("resize",reposition)
 window.visualViewport?.addEventListener("resize",reposition)
 window.visualViewport?.addEventListener("scroll",reposition)
 window.addEventListener("blur",close)
 new MutationObserver(()=>{if(field&&!field.isConnected)close()}).observe(document.body,{subtree:true,childList:true})
 window.workshopBack=()=>{
   if(menu){close();return true}
   const back=document.querySelector(".drawer [aria-label=Close], .shade.mobile, header .back")
   if(back){back.click();return true}
   return false
 }
})()
