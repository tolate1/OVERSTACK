// Narrow AST-based Canvas2D arity regression gate, not a general type checker.
// Node's bundled Acorn is private: CI pins the exact Node version used here.
// If unavailable, fail closed rather than silently skipping the gate.
'use strict';
const fs=require('node:fs');
const assert=require('node:assert/strict');
const acorn=require('internal/deps/acorn/acorn/dist/acorn');
const allowed={ellipse:[7,8],arc:[5,6],drawImage:[3,5,9]};
function audit(source,module=false){
 const tree=acorn.parse(source,{ecmaVersion:'latest',sourceType:module?'module':'script',locations:true});
 const issues=[],stack=[tree];
 while(stack.length){
  const n=stack.pop();if(!n||typeof n!=='object')continue;
  if(n.type==='CallExpression'&&n.callee.type==='MemberExpression'&&!n.callee.computed){
   const method=n.callee.property.name;
   if(Object.hasOwn(allowed,method)&&!n.arguments.some(x=>x.type==='SpreadElement')&&!allowed[method].includes(n.arguments.length)){
    issues.push({line:n.loc.start.line,column:n.loc.start.column+1,method,arity:n.arguments.length})
   }
  }
  for(const [k,v] of Object.entries(n))if(k!=='loc'&&v&&typeof v==='object'){
   if(Array.isArray(v)){for(const child of v)stack.push(child)}else stack.push(v)
  }
 }
 return issues;
}
assert.equal(audit('ctx.ellipse(x,y+7,15,4,0,TAU)').length,1);
assert.equal(audit('ctx.ellipse(x,y+7,15,4,0,0,TAU);ctx.arc(x,y,r,0,TAU);ctx.drawImage(img,0,0)').length,0);
assert.equal(audit('ctx.drawImage(img,x,y,w);ctx.arc(x,y,r,0);ctx.ellipse(x,y,r,r,0,0)').length,3);
assert.equal(audit('ctx.ellipse(...args);/* ctx.arc(x) */ const s="ctx.drawImage(x)";').length,0);
const args=process.argv.slice(2);
if(args[0]==='--self-test'){console.log('Canvas arity fixtures passed');process.exit(0)}
const [file,kind='script']=args;
if(!file)throw Error('Missing JavaScript input');
const issues=audit(fs.readFileSync(file,'utf8'),kind==='module');
for(const i of issues)console.error('Canvas arity violation '+i.method+' ('+i.arity+' arguments) at '+i.line+':'+i.column);
if(issues.length)process.exitCode=1;
