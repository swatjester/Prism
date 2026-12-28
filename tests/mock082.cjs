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
eval(script.replace('__OLD__',Buffer.from('INVALID EMPTY FILE').toString('base64'))+`
(async()=>{
 assert(locked);
 $('importDraft').files=[new Blob([Buffer.from('\\ufeff'+data,'utf16le')])];
 await $('importDraft').onchange({target:$('importDraft')});
 console.log($('message').textContent);
 assert(!locked&&rules.length===3);
 assert(Number($("limit").value)===2048);loadSaved(JSON.stringify({Version:8,Quality:32,ApplyLimit:1024,Rules:rules,Gradients:[]}));assert(Number($("limit").value)===1024);$("defaultLimit").onclick();assert(Number($("limit").value)===2048&&Number($("quality").value)===32);
 await save('save');await save('save');
 assert(writes===2&&picks===1);
 const id=require("node:crypto").createHash("sha256").update(disk).digest("hex").slice(0,12).toUpperCase();
 assert($("destination").textContent.includes(id));assert($("destination").textContent.includes("unconfirmed"));
 loadSaved(disk);assert(!locked&&rules.length===3);
 assert(Number($("limit").value)===2048);loadSaved(JSON.stringify({Version:8,Quality:32,ApplyLimit:1024,Rules:rules,Gradients:[]}));assert(Number($("limit").value)===1024);$("defaultLimit").onclick();assert(Number($("limit").value)===2048&&Number($("quality").value)===32);
 disk='external';await save('save');assert(writes===2&&disk==='external');
 disk='';await save('as');assert(writes===3&&picks===2);
 console.log('Passed recovery, repeated Save, reload, conflict and blank Save As');
})()`);
