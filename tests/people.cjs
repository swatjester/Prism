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
 assert(people.every(g=>!g.Enabled));
 assert.equal(socialCost(),0);
 $('groupList').value='3';$('groupList').onchange();
 $('members').value='Aster,Briar';$('members').oninput();
 $('groupEnabled').checked=true;$('groupEnabled').onchange();
 $('prefix10').value='🚨';$('prefix10').oninput();
 assert.equal(socialCost(),2);
 capture();$('undo').onclick();assert.equal(socialCost(),0);
 $('redo').onclick();assert.equal(socialCost(),2);
 await save('save');loadSaved(disk);
 assert.equal(people[3].Prefix,'🚨');
 assert.deepEqual(people[3].Names,['Aster','Briar']);
 assert.throws(()=>readDraft(JSON.stringify({...JSON.parse(disk),People:[{...people[3],Windows:[]}]})));
 loadSaved(data);assert(people.every(g=>!g.Enabled));
 console.log('People defaults, undo, save, validation and legacy import passed');
})() `);
