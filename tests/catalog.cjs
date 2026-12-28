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
assert.equal(rules.length,0);
const examples=[['a silver sword','weapons'],['an etched steel dagger','weapons'],['a leather pouch','containers'],['some blue arrows','ammo'],['a silver quiver of arrows','containers'],['a black shield','armor'],['a blue breastplate with a sword motif','armor'],['a red shortbow','weapons'],['a bone ring','']];
for(const [name,t] of examples)assert.equal(category(name),t,name);
assert.equal(category('a woven object',true),'containers');
assert.equal(suggest('a great hammer'),undefined);
assert.equal(suggest('a silver hammer'),'Silver');
assert.equal(suggest('a green quiver'),'Emerald');
rows=examples.map(([text,type])=>({text,type,path:'',name:'A',key:suggest(text)}));
$('filter').value='weapons';$('search').value='silver';list();
assert.equal($('matches').textContent,'1 found');
$('items').children[0].onclick();assert.equal($('phrase').value,'a silver sword');
assert.equal($('scope').value,'main,room,backpack');
assert.equal(rules.length,0);
$('commit').onclick();assert.equal(rules.length,1);
$('shortList').value='In a bag you see a silver sword.';
$('longList').value='You rummage through a bag and see a silver sword with a garnet.';
rules[0].Text='a silver sword with a garnet';pairLists();assert(!rules[0].Brief);rows=[];pairLists();assert.equal(rules[0].Brief,'a silver sword');
assert(genericBrief('a hip pouch')&&genericBrief('a belt bag'));
rows=[0,1].map(()=>({text:rules[0].Text,type:'weapons',name:'A',path:'',key:'Silver'}));
list();assert.equal($('matches').textContent,'2 found');$('items').children[1].onclick();assert.equal(index,0);assert.equal(rules.length,1);
$('name').value='Aurora';$('remember').onclick();assert.equal($('preset').value,'user:Aurora');$('preset').onchange();
assert.equal(custom.length,1);
console.log('Blank startup, categories, suggestions, combined search, add rule and pairing passed');
`);
