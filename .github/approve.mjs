import {inflateSync} from 'node:zlib'
import {pathToFileURL} from 'node:url'

const sizes=[16,20,24,32,40,48,64,96,128,256]
function check(ok,reason){if(!ok)throw Error(reason)}
export function validateICO(b){
  check(b.length>=166 && b.length<=1048576 && b.readUInt32LE(0)===65536 && b.readUInt16LE(4)===10,'ICO header')
  let offset=166
  for(const [i,n] of sizes.entries()){
    const k=6+i*16,end=offset+b.readUInt32LE(k+8)
    check(b[k]===n%256 && b[k+1]===n%256 && b.readUInt16LE(k+6)===32 && b.readUInt32LE(k+12)===offset && end<=b.length,'ICO layer')
    check(b.subarray(offset,offset+8).toString('hex')==='89504e470d0a1a0a','PNG')
    let p=offset+8,parts=[],done=false
    while(p<end){
      const len=b.readUInt32BE(p),type=b.toString('latin1',p+4,p+8),q=p+8+len
      check(q+4<=end && !done,'chunk bounds')
      let crc=-1
      for(let j=p+4;j<q;j++){
        crc^=b[j]
        for(let bit=0;bit<8;bit++)crc=crc&1?(crc>>>1)^0xedb88320:crc>>>1
      }
      check(((~crc)>>>0)===b.readUInt32BE(q),'CRC')
      if(p===offset+8)check(type==='IHDR'&&len===13&&b.readUInt32BE(p+8)===n&&b.readUInt32BE(p+12)===n&&b.subarray(p+16,q).toString('hex')==='0806000000','RGBA size')
      else if(type==='IDAT')parts.push(b.subarray(p+8,q))
      else if(type==='IEND')done=len===0
      else check(['sRGB','gAMA','pHYs','cHRM'].includes(type),'unexpected metadata')
      p=q+4
    }
    const stride=4*n+1,expected=n*stride
    check(done,'missing IEND')
    const pixels=inflateSync(Buffer.concat(parts),{maxOutputLength:expected})
    check(pixels.length===expected,'pixel data')
    for(let row=0;row<n;row++)check(pixels[row*stride]<=4,'PNG filter')
    offset=end
  }
  check(offset===b.length,'trailing bytes')
}

export function eligible(pr,files,reviews,role){
  if(pr.state!=='open'||pr.draft||pr.base.ref!=='main'||!/^icon\/[a-f0-9]{32}$/.test(pr.head.ref)
      ||pr.commits!==1||pr.changed_files!==1||files.length!==1)return false
  const file=files[0]
  if(file.status!=='added'||!/^Icons\/[^.\s<>:"/\\|?*\p{Cc}\p{Cf}][^<>:"/\\|?*\p{Cc}\p{Cf}]{0,79}\.ico$/u.test(file.filename)
      ||/^Icons\/(con|prn|aux|nul|com[0-9¹²³]|lpt[0-9¹²³])\./i.test(file.filename))return false
  const last=new Map()
  for(const review of reviews){
    if(['APPROVED','CHANGES_REQUESTED','DISMISSED'].includes(review.state))last.set(review.user.login,review)
  }
  return ![...last.values()].some(r=>r.state==='CHANGES_REQUESTED') &&
    [...last.values()].some(r=>r.state==='APPROVED'&&r.commit_id===pr.head.sha&&r.user.login!==pr.user.login&&
      ['admin','write','maintain'].includes(role.get(r.user.login)))
}

async function api(path,body){
  const res=await fetch('https://api.github.com/repos/'+process.env.GITHUB_REPOSITORY+'/'+path,{
    method:body?'PUT':'GET',redirect:'error',headers:{Authorization:'Bearer '+process.env.GITHUB_TOKEN,'Content-Type':'application/json'},
    body:body?JSON.stringify(body):undefined})
  check(res.ok,'GitHub HTTP '+res.status)
  return res.json()
}
function matchingEntries(tree,filename){
  check(tree.truncated===false&&Array.isArray(tree.tree),'incomplete tree')
  return tree.tree.filter(e=>e.path.toLowerCase()===filename.toLowerCase())
}

export async function processPR(number,request=api){
  const url='pulls/'+number,pr=await request(url)
  if(pr.draft||pr.commits!==1||pr.changed_files!==1)return
  const reviews=await request(url+'/reviews?per_page=100'),role=new Map()
  if(!reviews.length||reviews.length>=100)return
  for(const r of reviews)if(r.state==='APPROVED'&&r.commit_id===pr.head.sha)
    role.set(r.user.login,(await request('collaborators/'+encodeURIComponent(r.user.login)+'/permission')).permission)
  const files=await request(url+'/files')
  if(!eligible(pr,files,reviews,role))return
  const file=files[0],tree=await request('git/trees/'+pr.head.sha+'?recursive=1')
  const entries=matchingEntries(tree,file.filename)
  check(entries.length===1&&entries[0].mode==='100644'&&entries[0].sha===file.sha&&entries[0].size<=1048576,'duplicate or invalid file')
  const blob=await request('git/blobs/'+file.sha)
  validateICO(Buffer.from(blob.content,'base64'))
  const current=await request(url+'/reviews?per_page=100')
  check(current.length<100&&eligible(pr,files,current,role),'review changed')
  // A previous merge in this run may have added a case variant absent from the PR.
  const main=await request('git/trees/main?recursive=1')
  check(matchingEntries(main,file.filename).length===0,'duplicate on main')
  const result=await request(url+'/merge',{sha:pr.head.sha,merge_method:'squash',commit_title:'Add reviewed icon (#'+number+')',commit_message:''})
  check(result.merged,'not merged')
  console.log('Merged #'+number)
}
if(import.meta.url===pathToFileURL(process.argv[1]).href){
  const prs=await api('pulls?state=open&base=main&per_page=100')
  for(const pr of prs)if(pr.head.ref.startsWith('icon/')){
    try{await processPR(pr.number)}catch(e){console.error('Skipped #'+pr.number+': '+e.message);process.exitCode=1}
  }
}
