const fs=require('fs'),assert=require('assert');
const script=fs.readFileSync('source/Editor.html','utf8').split('<script>')[1].split('</script>')[0];
const data=JSON.stringify({Version:6,Rules:JSON.parse(fs.readFileSync('tests/legacy.json')),Gradients:[]});
const nodes={};
class Element{
 constructor(){this.children=[];this.options=[];this.value='';this.style={};this.dataset={}}
 add(o){this.options.push(o)}
 replaceChildren(){this.children=[]}
 append(...args){this.children.push(...args.filter(x=>typeof x==='object'))}
 checkValidity(){return true}
}
const Option=class{constructor(n,v=n){this.value=v}};
const document={getElementById:id=>nodes[id]??=new Element(),createElement:()=>new Element()};
const window=globalThis;
let writes=0,picks=0,disk='';
window.showSaveFilePicker=async()=>{picks++;return {isSameEntry:async other=>false,name:'GeniePrism.json',getFile:async()=>new Blob([disk]),createWritable:async()=>({write:async d=>{disk=d;writes++},close:async()=>{}})}};
const confirm=()=>true;
eval(script+`
(async()=>{
 loadSaved(data);assert(!$('autoApply').checked);
 const before=JSON.stringify(rules);
 assert.strictEqual(readCombat().Scope,'Result');assert.strictEqual(readCombat().Gradient,false);
 const base=cost(rules);
 assert.equal(chips10.length,24);
 const ramp=hitNames10.map((_,n)=>hitColor10(ember10Colors,n).join(','));
 assert.equal(new Set(ramp).size,24);
 ranks97.forEach((n,i)=>assert.equal(ramp[n],rgb10(ember10Colors[i]).join(',')));
 const prior=JSON.stringify(draftObject());
 chips10[23].onclick();$('genieGold').checked=true;preview97();
 assert.equal(JSON.stringify(draftObject()),prior);
 const savedState=readCombat();savedState.Stun.Colors[3]='#FFF370';savedState.Stops=tide97Colors;
 configureCombat(savedState);assert.deepStrictEqual(readCombat(),savedState);
 $('effectReset').onclick();assert.notEqual(readCombat().Stun.Colors[3],'#FFF370');
 assert.deepStrictEqual(readCombat().Stops,tide97Colors);
 console.log('24 distinct ranks, exact stops, preview isolation and legacy palette preservation passed');
 for(const Scope of ['Phrase','Result','Location'])for(const Gradient of [false,true]){
  const state={...readCombat(),Scope,Gradient,Enabled:true,Numbers:true};
  configureCombat(state);$('combatScope').onchange();
  assert($('count').textContent.includes(String(base+(Gradient?168:24))));
  await save('save');configureCombat();loadSaved(disk);
  assert.deepStrictEqual(readCombat(),state);assert.strictEqual(JSON.stringify(rules),before);
 }
 assert(!readCombat().Bleed.Enabled&&!readCombat().Stun.Enabled);
 for(const key of ["Bleed","Stun"]){const effect=critical10[key];effect.on.checked=true;effect.wells[1].value="#123456";effect.on.onchange()}
 assert($("count").textContent.includes(String(base+224)));
 await save("save");configureCombat();loadSaved(disk);
 assert(readCombat().Bleed.Enabled&&readCombat().Stun.Colors[1]==="#123456");
 const broken=JSON.parse(disk);broken.Combat.Bleed.Colors=[];assert.throws(()=>readDraft(JSON.stringify(broken)));
 console.log('All combat scope/gradient saves, reloads and estimates passed');
 for(const flag of [true,false]){
  $('autoApply').checked=flag;$('autoApply').onchange();
  await save('save');assert.strictEqual(JSON.parse(disk).AutoApply,flag);
  $('autoApply').checked=!flag;loadSaved(disk);assert.strictEqual($('autoApply').checked,flag);
  assert.strictEqual(JSON.stringify(rules),before);
 }
 console.log('Legacy default off, toggle on/off, saved reload and rule preservation passed');
})()`);
