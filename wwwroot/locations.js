async function loadLocations(){
  const data=await (await fetch('/locations.json')).json();
  for(const input of document.querySelectorAll('input[name=location]')){
    const fields=['Country','State','City'].map(name=>{
      const select=document.createElement('select');
      select.setAttribute('aria-label',name);
      input.parentNode.insertBefore(select,input);
      return select;
    });
    function populate(i){
      const select=fields[i],name=['Country','State','City'][i];
      select.replaceChildren(new Option('Select '+name,''));
      const parent=i===0 ? 0 : Number(fields[i-1].value);
      for(const row of data[name].filter(r=>r.parent===parent).sort((a,b)=>a.name.localeCompare(b.name))){
        select.add(new Option(row.name,String(row.id)));
      }
      select.disabled=select.length<2;
      if(i<2)populate(i+1);
    }
    fields.forEach((select,i)=>select.onchange=()=>{
      if(i<2)populate(i+1);
      input.value=fields.filter(f=>f.value).map(f=>f.selectedOptions[0].text).reverse().join(', ');
    });
    populate(0);
  }
}
loadLocations().catch(()=>console.warn('Enter your location manually.'));
