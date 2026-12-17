import websockets,asyncio,json,base64,hashlib
def digest(s):return base64.b64encode(hashlib.sha256(s.encode()).digest()).decode()
dropped=False
async def serve(ws):
 global dropped
 async def send(op,**data):await ws.send(json.dumps(dict(op=op,d=data),ensure_ascii=False))
 await send(0,rpcVersion=1,authentication=dict(salt="salt0",challenge="challenge1"))
 h=json.loads(await ws.recv());assert h["d"]["eventSubscriptions"]==8
 if h['d'].get('authentication')!=digest(digest("testpw"+"salt0")+"challenge1"):
  await ws.close(4009,"Invalid password");return
 await send(2,negotiatedRpcVersion=1)
 muted=False
 async for message in ws:
  msg=json.loads(message)
  if msg['op']==3:
   await send(2,negotiatedRpcVersion=1)
   if msg['d']['eventSubscriptions']==65544:
    await send(5,eventType="InputVolumeMeters",eventData=dict(inputs=[dict(inputName='Mic',inputLevelsMul=[[0.02,0.33,0.8],[0.1,0.5,0.7]])]))
   continue
  d=msg['d'];t=d['requestType'];data={}
  src=d['requestData'].get('inputName')
  if t=='GetInputList':data={'inputs':[{'inputName':s,'inputKind':'wasapi_input_capture'} for s in ['Mic','Микрофон Ё','Drop','Invalid']]}
  if src=='Invalid':
   await send(7,requestId=d['requestId'],requestStatus=dict(result=False,code=604));continue
  if t=='SetInputMute':
   muted=d['requestData']['inputMuted'];print(src,'write',muted,flush=True)
   if src=='Drop' and not muted and not dropped:
    dropped=True
    await ws.close(1001,'simulated disconnect');return
   await send(5,eventType='InputMuteStateChanged',eventData=dict(inputName=src,inputMuted=muted))
  if t=='GetInputMute':data=dict(inputMuted=muted)
  await send(7,requestId=d['requestId'],requestStatus=dict(result=True),responseData=data)
async def main():
 async with websockets.serve(serve,'127.0.0.1',18455):await asyncio.Future()
asyncio.run(main())
