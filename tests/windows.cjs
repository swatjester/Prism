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
let writes=0,picks=0,disk='';
window.showSaveFilePicker=async()=>{picks++;return {isSameEntry:async other=>false,name:'GeniePrism.json',getFile:async()=>new Blob([disk]),createWritable:async()=>({write:async d=>{disk=d;writes++},close:async()=>{}})}};
const confirm=()=>true;
nodes.templateDialog={showModal(){},close(){}};
eval(script+`
(async()=>{
 const oldRules=[
 {Text:'a long silver sword with roses',Window:'backpack',Colors:['#aaccff'],Sharp:true,Background:'#232323',Brief:'a long silver sword'},
 {Text:'a gold ring',Window:'backpack',Colors:['#aaaaaa']},
 {Text:'daffodil yellow arrows',Window:'*',Colors:['#ffff00'],ArrowForms:true},
 {Text:'a coat',Window:'room,main',Colors:['#cccccc']}];
 const raw=JSON.stringify({Version:8,Quality:32,Rules:oldRules,ApplyLimit:2048});
 readDraft(raw);loadSaved(raw);
 assert.equal(newWindow,'main,room,backpack');assert.equal($('scope').value,'backpack');
 assert.deepEqual(scopeMatches('main,room',''),[3]);
 assert.deepEqual(scopeMatches('backpack','a long silver sword'),[0]);
 assert(!changeWindows([0,2],'backpack','main'));
 assert(changeWindows([0],'backpack',newWindow));capture();
 assert.deepEqual(rules,[{...oldRules[0],Window:newWindow},...oldRules.slice(1)]);
 assert.equal($('scope').value,newWindow);
 $('undo').onclick();assert.deepEqual(rules,oldRules);
 $('redo').onclick();assert.equal(rules[0].Window,newWindow);
 $('defaultWindow').value='main';$('defaultWindow').onchange();capture();
 assert.equal($('scope').value,'main,room,backpack');
 await save('save');assert.equal(JSON.parse(disk).DefaultWindow,'main');
 loadSaved(disk);edit(-1);assert.equal($('scope').value,'main');
 rows=[{text:'a copper pendant',type:'',path:'',name:'A'},{text:'a gold ring',type:'',path:'',name:'A'}];
 $('filter').value='all';list();$('items').children[0].onclick();assert.equal($('scope').value,'main');
 assert(!changeWindows([1],'backpack','main'));
 $('scope').value='room';$('scope').onchange();$('defaultWindow').value='*';$('defaultWindow').onchange();
 assert.equal($('scope').value,'room');
 $('items').children[1].onclick();assert.equal($('scope').value,'backpack');
 assert.throws(()=>readDraft(JSON.stringify({...JSON.parse(raw),DefaultWindow:'wrong'})),/window/);
 console.log('Catalog defaults, saved overrides, bulk undo, brief search, exceptions and dirty guards passed');
})()`);
