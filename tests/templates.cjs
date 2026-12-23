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
nodes.templateDialog={showModal(){},close(){}};
eval(script+`
(async()=>{
 assert.equal(templates().length,15);
 assert.equal($('extras').children.length,15);
 loadSaved(data);
 const before=JSON.stringify(rules);
 $('newTemplate').onclick();$('templateName').value='Midnight';
 $('templateBg').checked=true;$('templateColor').value='#ffeeee';$('templatePlus').onclick();
 $('updateTemplate').onclick();assert.equal(templates().length,16);
 assert.equal(custom[0].Colors.length,4);
 openTemplate(templates().find(p=>p.Name==='Midnight'));$('templateName').value='Twilight';$('updateTemplate').onclick();
 assert.equal(custom[0].Name,'Twilight');
 openTemplate(templates()[0]);$('deleteTemplate').onclick();assert.equal(templates().length,15);
 openTemplate(templates().find(p=>p.Name==='Fire'));swatches=['#abcdab'];$('updateTemplate').onclick();
 assert.equal(templates().length,15);assert.equal(templates().find(p=>p.Name==='Fire').Colors[0],'#abcdab');
 await save('save');loadSaved(disk);
 assert.equal(templates().length,15);assert.equal(custom[0].Background,'#ffeeee');
 assert.equal(JSON.stringify(rules),before);
 openTemplate(templates().find(p=>p.Name==='Twilight'));$('deleteTemplate').onclick();
 $('restoreTemplates').onclick();assert.equal(templates().length,15);
 assert.equal(templates().find(p=>p.Name==='Fire').Colors[0],'#abcdab');
 assert.equal(JSON.stringify(rules),before);
 console.log('15 templates, create, rename, backing, edit, delete, restore, reload and item preservation passed');
})()`);
