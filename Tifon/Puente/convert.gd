extends SceneTree

func _initialize():
 var out = OS.get_cmdline_user_args()[0]
 DirAccess.make_dir_recursive_absolute(out)
 if OS.get_cmdline_user_args()[1] == "models":
  for file in DirAccess.get_files_at("res://"):
   if file.ends_with(".glb") and FileAccess.get_file_as_bytes("res://"+file).size() > 100:
    if repack(ProjectSettings.globalize_path("res://"+file),out+"/"+file) != OK:
     push_error("Error al convertir " + file)
     quit(1)
     return
  quit()
  return
 for f in DirAccess.get_files_at("res://.godot/imported"):
  if not f.ends_with(".scn") or f.get_slice(".",0) != OS.get_cmdline_user_args()[1]: continue
  var scene = load("res://.godot/imported/"+f)
  if scene == null: quit(1);return
  var root = scene.instantiate()
  var doc = GLTFDocument.new()
  doc.image_format = "PNG"
  var state = GLTFState.new()
  if doc.append_from_scene(root,state) != OK or doc.write_to_filesystem(state,out+"/"+f.get_slice(".",0)+".glb") != OK:
   quit(1)
   return
  root.free()
  print("Exportado ", f)
 if OS.get_cmdline_user_args()[1] != "wear": quit();return
 for n in ["wear_a","wear_b"]:
  var tex = load("res://"+n+".res")
  tex.get_image().save_png(out+"/"+n+".png")
 quit()

func repack(path, dest):
 var src = FileAccess.get_file_as_bytes(path)
 var end = 20+src.decode_u32(12)
 var obj = JSON.parse_string(src.slice(20,end).get_string_from_utf8())
 if not "EXT_texture_webp" in obj.get("extensionsUsed",[]):
  return DirAccess.copy_absolute(path,dest)
 var buf = src.slice(end+8)
 for pic in obj.images:
  if pic.mimeType != "image/webp": continue
  var v = obj.bufferViews[int(pic.bufferView)]
  var start = int(v.get("byteOffset",0))
  var img = Image.new()
  if img.load_webp_from_buffer(buf.slice(start,start+int(v.byteLength))) != OK: return ERR_FILE_CORRUPT
  var png = img.save_png_to_buffer()
  v.byteOffset = buf.size()
  v.byteLength = png.size()
  pic.mimeType = "image/png"
  buf.append_array(png)
  while buf.size()%4: buf.append(0)
 for t in obj.textures:
  if t.get("extensions",{}).has("EXT_texture_webp"):
   t.source = t.extensions.EXT_texture_webp.source
   t.extensions.erase("EXT_texture_webp")
   if t.extensions.is_empty(): t.erase("extensions")
 for a in ["extensionsUsed","extensionsRequired"]:
  if obj.has(a):
   obj[a].erase("EXT_texture_webp")
   if obj[a].is_empty(): obj.erase(a)
 obj.buffers[0].byteLength = buf.size()
 var header = JSON.stringify(obj,"",false,true).to_utf8_buffer()
 while header.size()%4: header.append(32)
 var f = FileAccess.open(dest, FileAccess.WRITE)
 f.store_32(0x46546c67)
 f.store_32(2)
 f.store_32(28+header.size()+buf.size())
 f.store_32(header.size())
 f.store_32(0x4e4f534a)
 f.store_buffer(header)
 f.store_32(buf.size())
 f.store_32(0x004e4942)
 f.store_buffer(buf)
 f.close()
 return OK
