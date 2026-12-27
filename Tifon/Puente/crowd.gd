extends SceneTree
func _initialize():
 var base = OS.get_cmdline_user_args()[0]
 for name in DirAccess.get_files_at("res://crowd"):
  if not name.ends_with(".res"): continue
  var body = load("res://crowd/"+name)
  if not body or not body.mesh: quit(1);return
  var out = FileAccess.open(base+"/Import/"+name.get_basename()+".vat",FileAccess.WRITE)
  var data = JSON.stringify(body.clips).to_utf8_buffer()
  out.store_32(data.size())
  out.store_buffer(data)
  out.store_32(body.poses.get_width())
  out.store_32(body.poses.get_height())
  out.store_buffer(body.poses.get_data())
  out.store_32(body.mesh.get_surface_count())
  for s in body.mesh.get_surface_count():
   var a = body.mesh.surface_get_arrays(s)
   out.store_32(a[0].size())
   for i in [Mesh.ARRAY_VERTEX,Mesh.ARRAY_NORMAL,Mesh.ARRAY_TANGENT,Mesh.ARRAY_TEX_UV]:
    out.store_buffer(a[i].to_byte_array())
   for i in [Mesh.ARRAY_CUSTOM0,Mesh.ARRAY_CUSTOM1,Mesh.ARRAY_CUSTOM2]:
    out.store_buffer(a[i])
   out.store_32(a[Mesh.ARRAY_INDEX].size())
   out.store_buffer(a[Mesh.ARRAY_INDEX].to_byte_array())
  out.close()
  print(name," ",body.poses.get_size())
 for layer in ["albedo","normal"]:
  var img = Image.new()
  if img.load_webp_from_buffer(FileAccess.get_file_as_bytes("res://crowd/"+layer+".webp")) != OK: quit(1);return
  for i in 24:
   if img.get_region(Rect2(i%4*2048,int(i/4)*2048,2048,2048)).save_png(base+"/Assets/Skins/"+layer+str(i)+".png") != OK: quit(1);return
 quit()
