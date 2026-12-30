import json, pathlib, xml.etree.ElementTree as ET
path=pathlib.Path
assets=json.load(open('Desktop/obj/project.assets.json'))
with open('licenses/NOTICE.txt','w') as out:
 print("Third-party software inventory. Original projects retain their respective rights.\n.NET 10.0.16 and ASP.NET Core, Microsoft and contributors, MIT. See bundled runtime notices.\nDM Sans (static instance), OFL.txt. js-sha256 0.11.1, SHA-LICENSE.txt.\n",file=out)
 for key,x in sorted(assets['libraries'].items()):
  if x['type']!='package': continue
  folder=path(next(iter(assets['packageFolders'])))/x['path']
  meta=ET.parse(next(folder.glob('*.nuspec'))).find('{*}metadata')
  def field(n):return meta.findtext('{*}'+n)
  print(key,field('license') or field('licenseUrl'),field('copyright') or field('authors'),field('projectUrl') or '',file=out)
