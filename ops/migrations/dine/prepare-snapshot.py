import argparse,json,uuid,hashlib,copy
from pathlib import Path
parser=argparse.ArgumentParser(description='Prepare a reviewed single-owner legacy snapshot; no network writes.')
parser.add_argument('directory',type=Path)
parser.add_argument('--source-project',required=True)
args=parser.parse_args();root=args.directory
source_project=args.source_project
s=json.loads((root/'source-snapshot.json').read_text());u=s['user'];tables=s['tables'];assert len(s['restaurants'])==1
lifecycle=json.loads((root/'source-auxiliary.json').read_text())['lifecycle']
if lifecycle and (lifecycle['status']!='active' or lifecycle.get('frozen_until') or lifecycle.get('annual_extension_pending')):raise RuntimeError('Source lifecycle requires separate review')
if s['mfa']:raise RuntimeError('MFA migration requires separate review')
org=str(uuid.uuid5(uuid.NAMESPACE_URL,'https://huzstudio.com/migrations/supabase/'+source_project+'/'+u['id']))
restaurant=s['restaurants'][0];meta=u['raw_app_meta_data'];assets={}
oldlogo=meta['business_information'].get('logo_key')
if oldlogo:assets[oldlogo]='dine/'+org+'/logo/'+str(uuid.uuid5(uuid.NAMESPACE_URL,oldlogo))+'.webp'
def rewrite(v):
 if isinstance(v,dict):return {k:rewrite(x) for k,x in v.items()}
 if isinstance(v,list):return [rewrite(x) for x in v]
 return assets.get(v,v) if isinstance(v,str) else v
def fields(row,keys):return {key:rewrite(row[key]) for key in keys if key in row}
menus=[]
for menu in tables['menus']:
 tree=fields(menu,['name','description','currency','is_active','sort_order','experience']);tree['categories']=[]
 for category in sorted([c for c in tables['menu_categories'] if c['menu_id']==menu['id']],key=lambda c:(c['sort_order'],c['id'])):
  node=fields(category,['id','name','description','is_visible','sort_order','created_at','updated_at']);node['products']=[]
  for product in sorted([p for p in tables['menu_products'] if p['category_id']==category['id']],key=lambda p:(p['sort_order'],p['id'])):
   out=fields(product,['id','name','description','price_minor','image_key','ingredients','allergens','tags','is_visible','is_available','is_featured','sort_order','created_at','updated_at']);out['option_groups']=[]
   for group in sorted([g for g in tables['menu_option_groups'] if g['product_id']==product['id']],key=lambda g:(g['sort_order'],g['id'])):
    g=fields(group,['id','name','kind','min_selections','max_selections','sort_order','created_at','updated_at']);g['options']=[fields(o,['id','name','price_minor','is_available','sort_order','created_at','updated_at']) for o in sorted([o for o in tables['menu_options'] if o['group_id']==g['id']],key=lambda o:(o['sort_order'],o['id']))];out['option_groups'].append(g)
   node['products'].append(out)
  tree['categories'].append(node)
 menus.append({'source':menu,'draft':tree})
settings={k:rewrite(meta[k]) for k in ('business_information','onboarding_completed','onboarding_completed_steps','dine_subscription','qr_designs') if k in meta}
settings.setdefault('dine_subscription',{'plan':'free','status':'active'});settings.setdefault('qr_designs',{});settings['dine_locale']=u['raw_user_meta_data'].get('dine_locale','tr')
settings['legacy_import']={'source_user_metadata':rewrite(u['raw_user_meta_data']),'source_app_metadata':rewrite(meta),'source_lifecycle':json.loads((root/'source-auxiliary.json').read_text())['lifecycle'],'source':source_project,'user_id':u['id'],'source_sha256':hashlib.sha256((root/'source-snapshot.json').read_bytes()).hexdigest(),'custom_domain_exception':meta.get('dine_custom_domain_exception'),'one_time_import':meta.get('dine_one_time_import')}
settings['legacy_import']['quota_baseline']={'menus':len(tables['menus']),'categories_by_menu':{m['id']:sum(1 for c in tables['menu_categories'] if c['menu_id']==m['id']) for m in tables['menus']},'products_by_category':{c['id']:sum(1 for product in tables['menu_products'] if product['category_id']==c['id']) for c in tables['menu_categories']},'social_links':len(meta['business_information'].get('social_links',[]))}
prepared={'user_id':u['id'],'organization_id':org,'restaurant':restaurant,'settings':settings,'menus':menus,'versions':rewrite(tables['menu_versions']),'publications':tables['menu_publications'],'backups':rewrite(tables['menu_backups']),'events':tables['menu_operation_events'],'domains':rewrite(s['domains']),'assets':assets}
p=root/'prepared.json';p.write_text(json.dumps(prepared,ensure_ascii=False));p.chmod(0o600)
print('prepared',len(menus),'menus',sum(len(m['draft']['categories']) for m in menus),'categories',sum(len(c['products']) for m in menus for c in m['draft']['categories']),'products; no target writes')
print('organization',org)
print('backup columns',list(tables['menu_backups'][0]));print('event columns',list(tables['menu_operation_events'][0]))
