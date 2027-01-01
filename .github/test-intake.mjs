import {eligible,validateICO} from './approve.mjs'
import assert from 'node:assert/strict'
import fs from 'node:fs'
const pr={state:'open',base:{ref:'main'},head:{ref:'icon/'+'a'.repeat(32),sha:'abc'},user:{login:'author'},commits:1,changed_files:1}
const review={state:'APPROVED',commit_id:'abc',user:{login:'maintainer'}}
const files=[{filename:'Icons/New.ico',status:'added'}]
const role=new Map([['maintainer','write']])
assert(eligible(pr,files,[review],role))
assert(!eligible(pr,files,[],role))
assert(!eligible(pr,files,[review],new Map()))
assert(!eligible(pr,files,[{...review,commit_id:'old'}],role))
assert(!eligible(pr,files,[review,{...review,state:'DISMISSED'}],role))
assert(!eligible(pr,[{...files[0],status:'modified'}],[review],role))
assert(!eligible(pr,[{...files[0],filename:'Icons/../evil.ico'}],[review],role))
assert(!eligible({...pr,user:review.user},files,[review],role))
const b=fs.readFileSync('Icons/微信.ico')
validateICO(b)
b[256]^=1
assert.throws(()=>validateICO(b))
console.log('Icon intake tests passed')
