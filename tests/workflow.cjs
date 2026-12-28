const fs=require('fs'),assert=require('assert');
const script=fs.readFileSync('source/Editor.html','utf8').split('<script>')[1].split('</script>')[0];
const data=JSON.stringify({Version:6,Rules:JSON.parse(fs.readFileSync('tests/legacy.json')),Gradients:[]});
const nodes={};
class Element{
 constructor(){this.children=[];this.options=[];this.value='';this.style={};this.dataset={}}
 select(){} focus(){}
 add(o){this.options.push(o)}
 replaceChildren(){this.children=[]}
 append(...args){this.children.push(...args.filter(x=>typeof x==='object'))}
 checkValidity(){return true}
}
const Option=class{constructor(n,v=n){this.value=v}};
const document={getElementById:id=>nodes[id]??=new Element(),createElement:()=>new Element()};
const window=globalThis;
let writes=0,picks=0,disk='',dialogs=[];
window.showSaveFilePicker=async opts=>{dialogs.push(opts.id);picks++;return {isSameEntry:async other=>false,name:'GeniePrism.json',getFile:async()=>new Blob([disk]),createWritable:async()=>({write:async d=>{disk=d;writes++},close:async()=>{}})}};
const confirm=()=>true;
nodes.templateDialog={showModal(){},close(){}};
eval(script+`
(async()=>{
 const state=()=>$('saveState').textContent;
 const action=id=>{$(id).onclick();capture()};
 const type=(id,value)=>{$(id).value=value;$(id).oninput();capture($(id))};
 assert.equal(state(),'New draft');
 type('phrase','a red');type('phrase','a red sash');
 assert.equal(undoStack.length,1);action('commit');
 assert.equal(state(),'Unsaved changes');
 await save('save');assert.equal(state(),'File saved');
 const original=disk;
 assert.deepEqual(dialogs,["prism-config"]);assert($("destination").textContent.includes("unconfirmed"));
 action('duplicateRule');assert.equal(index,-1);assert.equal($('brief').value,'');
 action('commit');assert.equal(rules.length,1);
 type('phrase','a green sash');action('commit');assert.equal(rules.length,2);
 action('undo');assert.equal(rules.length,1);assert(dirty);
 action('redo');assert.equal(rules.length,2);assert.equal(disk,original);
 action('undo');type('phrase','a purple sash');assert.equal(redoStack.length,0);
 action('commit');
 openTemplate(templates().find(p=>p.Name==='Cookies & Cream'));
 action('duplicateTemplate');action('updateTemplate');
 assert(custom[0].Sharp&&custom[0].Background==='#79746F');
 assert(templates().some(p=>p.Name==='Cookies & Cream'));
 action('undo');assert.equal(custom.length,0);
 action('redo');assert.equal(custom.length,1);
 await save('save');assert.equal(state(),'File saved');
 action('undo');assert.equal(state(),'Unsaved changes');
 action('redo');assert.equal(state(),'File saved');
 const saved=disk;
 setPreset('Gold');action('favorite');
 assert.equal(matchTemplates('')[0].id,'Gold');assert.equal(state(),'File saved');
 for(const p of templates().slice(0,12))noteUsed(p.id);
 assert.equal(prefs.recent.length,8);assert.equal(prefs.recent[0],templates()[11].id);
 $('compact').checked=true;$('compact').onchange();capture();
 assert.equal($('rules').className,'compact');assert.equal(state(),'File saved');
 assert.equal(disk,saved);
 await save("as");assert.deepEqual(dialogs,["prism-config","prism-export"]);
 for(let i=0;i<60;i++){type('phrase','a sash '+i);capture()}
 assert.equal(undoStack.length,50);
 console.log('History, saved state, rule/template copies, favorites, recents and compact mode passed');
})()`);
