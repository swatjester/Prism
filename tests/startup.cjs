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
 for(const flag of [true,false]){
  $('autoApply').checked=flag;$('autoApply').onchange();
  await save('save');assert.strictEqual(JSON.parse(disk).AutoApply,flag);
  $('autoApply').checked=!flag;loadSaved(disk);assert.strictEqual($('autoApply').checked,flag);
  assert.strictEqual(JSON.stringify(rules),before);
 }
 console.log('Legacy default off, toggle on/off, saved reload and rule preservation passed');
})()`);
