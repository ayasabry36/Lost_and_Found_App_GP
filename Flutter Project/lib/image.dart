import 'dart:io';
import 'package:flutter/material.dart';
import 'package:image_picker/image_picker.dart';
import 'package:http/http.dart' as http;
import 'package:path/path.dart';

class ImageUploadPage extends StatefulWidget {
  @override
  _ImageUploadPageState createState() => _ImageUploadPageState();
}

class _ImageUploadPageState extends State<ImageUploadPage> {
  File? _image;
  String? _uploadedImageUrl;

  // اختيار الصورة ورفعها تلقائيًا
  Future<void> _pickAndUploadImage(ImageSource source) async {
    final pickedFile = await ImagePicker().pickImage(source: source);
    if (pickedFile != null) {
      setState(() {
        _image = File(pickedFile.path);
      });

      // رفع الصورة تلقائيًا بعد اختيارها
      await _uploadImage();
    }
  }

  // رفع الصورة إلى الـ API
  Future<void> _uploadImage() async {
    if (_image == null) return;

    var request = http.MultipartRequest(
      'POST',
      Uri.parse('http://localhost:5000/api/ImageUpload/upload'),
    );

    request.files.add(await http.MultipartFile.fromPath(
      'file',
      _image!.path,
      filename: basename(_image!.path),
    ));

    var response = await request.send();

    if (response.statusCode == 200) {
      var responseData = await response.stream.bytesToString();
      setState(() {
        _uploadedImageUrl = responseData; // يُفضل تحويل الـ JSON إلى خريطة
      });
    } else {
      print("Failed to upload image");
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: Text("رفع صورة تلقائيًا")),
      body: Column(
        mainAxisAlignment: MainAxisAlignment.center,
        children: [
          _image != null
              ? Image.file(_image!, height: 200)
              : Icon(Icons.image, size: 100, color: Colors.grey),
          SizedBox(height: 20),
          Row(
            mainAxisAlignment: MainAxisAlignment.center,
            children: [
              ElevatedButton.icon(
                onPressed: () => _pickAndUploadImage(ImageSource.gallery),
                icon: Icon(Icons.photo_library),
                label: Text("المعرض"),
              ),
              SizedBox(width: 10),
              ElevatedButton.icon(
                onPressed: () => _pickAndUploadImage(ImageSource.camera),
                icon: Icon(Icons.camera),
                label: Text("الكاميرا"),
              ),
            ],
          ),
          SizedBox(height: 20),
          _uploadedImageUrl != null
              ? Text("تم الرفع بنجاح:\n$_uploadedImageUrl")
              : SizedBox.shrink(),
        ],
      ),
    );
  }
}
