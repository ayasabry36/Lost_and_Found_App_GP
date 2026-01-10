import 'dart:convert';
import 'dart:io';
import 'package:flutter/material.dart';
import 'package:http/http.dart' as http;
import 'package:shared_preferences/shared_preferences.dart';
import 'package:image_picker/image_picker.dart';
import 'package:permission_handler/permission_handler.dart';

class EditItemPage extends StatefulWidget {
  final int itemId;

  const EditItemPage({super.key, required this.itemId});

  @override
  _EditItemPageState createState() => _EditItemPageState();
}

class _EditItemPageState extends State<EditItemPage> {
  final GlobalKey<FormState> _formKey = GlobalKey<FormState>();
  final TextEditingController _descriptionController = TextEditingController();
  final TextEditingController _photoUrlController = TextEditingController();
  final TextEditingController _locationController = TextEditingController();
  String _status = "Lost"; // "Lost", "Found"
  int? _selectedSubCategory;
  bool _isLoading = false;
  late String baseUri;
  Map<String, dynamic>? _itemData;
  File? _newImage;
  String? _imageUrl;

  @override
  void initState() {
    super.initState();
    _setBaseUri();
    _loadItemData();
    _requestPermissions();
  }

  Future<void> _requestPermissions() async {
    await Permission.photos.request();
    await Permission.camera.request();
  }

  void _setBaseUri() {
    baseUri = "http://localhost:5000/api"; // تحديث رابط الـ API
  }

  Future<void> _loadItemData() async {
    setState(() => _isLoading = true);
    try {
      final prefs = await SharedPreferences.getInstance();
      String? token = prefs.getString('token'); // تأكد من وجود التوكن هنا

      if (token == null) {
        throw Exception('Token is missing');
      }

      final response = await http.get(
        Uri.parse('$baseUri/items/${widget.itemId}'),
        headers: {
          "Authorization": "Bearer $token",
        },
      );

      if (response.statusCode == 200) {
        final data = jsonDecode(response.body);
        setState(() {
          _itemData = data;
          _descriptionController.text = data['description'];
          _photoUrlController.text =
              data['photoURL'] ?? ''; // في حال كان photoURL فارغًا
          _imageUrl = data['photoURL']; // تخزين رابط الصورة
          _locationController.text = data['location'];
          _status = data['status'];
          _selectedSubCategory = data['subCategoryId'];
        });
      } else {
        throw Exception('Failed to load item data: ${response.statusCode}');
      }
    } catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(content: Text("Failed to load item data: ${e.toString()}")));
    } finally {
      setState(() => _isLoading = false);
    }
  }

  Future<void> _requestCameraPermission() async {
    var status = await Permission.camera.request();
    if (status.isDenied) {
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text("Camera permission is required!")),
      );
    }
  }

  Future<void> _pickImage(ImageSource source) async {
    final pickedFile = await ImagePicker().pickImage(source: source);
    if (pickedFile == null) return;

    setState(() {
      _newImage = File(pickedFile.path);
    });

    await _uploadImage();
  }

  Future<void> _uploadImage() async {
    if (_newImage == null) return;

    try {
      var request = http.MultipartRequest(
          'POST', Uri.parse('$baseUri/ImageUpload/upload'));
      request.files
          .add(await http.MultipartFile.fromPath('file', _newImage!.path));

      var response = await request.send();
      if (response.statusCode == 200) {
        var responseData = await response.stream.bytesToString();

        setState(() {
          _imageUrl = responseData.trim(); // تأكد من إزالة أي فراغات غير ضرورية
          _photoUrlController.text = _imageUrl!;
        });

        print("Uploaded image URL: $_imageUrl"); // طباعة الرابط للتأكد
      } else {
        throw Exception("Failed to upload image: ${response.statusCode}");
      }
    } catch (e) {
      print("Upload error: $e");
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text("Failed to upload image. Please try again.")),
      );
    }
  }

  Future<void> _submitForm() async {
    if (_formKey.currentState!.validate()) {
      setState(() => _isLoading = true);

      final updatedFields = <String, dynamic>{};

      if (_descriptionController.text.trim().isNotEmpty) {
        updatedFields["description"] = _descriptionController.text.trim();
      }

      if (_imageUrl != null && _imageUrl!.isNotEmpty) {
        updatedFields["photoURL"] = _imageUrl!;
      }

      if (_locationController.text.trim().isNotEmpty) {
        updatedFields["location"] = _locationController.text.trim();
      }

      if (_status.isNotEmpty) {
        updatedFields["status"] = _status;
      }

      if (_selectedSubCategory != null) {
        updatedFields["subCategoryId"] = _selectedSubCategory;
      }

      try {
        final prefs = await SharedPreferences.getInstance();
        final token = prefs.getString('token');

        if (token == null) {
          throw Exception('Token is missing');
        }

        // هنا يتم إرسال التحديثات إلى الـ API
        final response = await http.put(
          Uri.parse('$baseUri/items/${widget.itemId}'),
          headers: {
            "Content-Type": "application/json",
            "Authorization": "Bearer $token", // إضافة التوكن في رأس الطلب
          },
          body: jsonEncode(updatedFields),
        );

        setState(() => _isLoading = false);

        if (response.statusCode == 204) {
          ScaffoldMessenger.of(context).showSnackBar(
            SnackBar(content: Text("Item updated successfully!")),
          );
          Navigator.pop(context, true); // إرجاع true عند النجاح
        } else {
          ScaffoldMessenger.of(context).showSnackBar(SnackBar(
              content: Text("Failed to update item: ${response.body}")));
          print(response.body);
        }
      } catch (e) {
        setState(() => _isLoading = false);
        ScaffoldMessenger.of(context).showSnackBar(SnackBar(
            content: Text("Failed to submit item data: ${e.toString()}")));
      }
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: Text("Edit Item"),
      ),
      body: Padding(
        padding: const EdgeInsets.all(16.0),
        child: Form(
          key: _formKey,
          child: ListView(
            children: [
              _isLoading
                  ? Center(child: CircularProgressIndicator())
                  : Column(
                      children: [
                        TextFormField(
                          controller: _descriptionController,
                          decoration: InputDecoration(
                            labelText: "Description",
                            prefixIcon: Icon(Icons.description),
                            border: OutlineInputBorder(
                                borderRadius: BorderRadius.circular(10)),
                          ),
                          validator: (value) => value!.isEmpty
                              ? "Please enter a description"
                              : null,
                        ),
                        SizedBox(height: 20),
                        _imageUrl != null
                            ? Image.network(_imageUrl!, height: 200)
                            : Container(),
                        SizedBox(height: 10),
                        Row(
                          mainAxisAlignment: MainAxisAlignment.center,
                          children: [
                            ElevatedButton.icon(
                              onPressed: () => _pickImage(ImageSource.gallery),
                              icon: Icon(Icons.photo_library),
                              label: Text("Gallery"),
                            ),
                            SizedBox(width: 10),
                            ElevatedButton.icon(
                              onPressed: () => _pickImage(ImageSource.camera),
                              icon: Icon(Icons.camera),
                              label: Text("Camera"),
                            ),
                          ],
                        ),
                        SizedBox(height: 20),
                        TextFormField(
                          controller: _locationController,
                          decoration: InputDecoration(
                            labelText: "Location",
                            prefixIcon: Icon(Icons.location_on),
                            border: OutlineInputBorder(
                                borderRadius: BorderRadius.circular(10)),
                          ),
                          validator: (value) =>
                              value!.isEmpty ? "Please enter a location" : null,
                        ),
                        SizedBox(height: 20),
                        DropdownButtonFormField<String>(
                          value: _status,
                          decoration: InputDecoration(
                            labelText: "Status",
                            prefixIcon: Icon(Icons.warning),
                            border: OutlineInputBorder(
                                borderRadius: BorderRadius.circular(10)),
                          ),
                          items: ['Lost', 'Found']
                              .map<DropdownMenuItem<String>>(
                                (status) => DropdownMenuItem<String>(
                                  value: status,
                                  child: Text(status),
                                ),
                              )
                              .toList(),
                          onChanged: (value) =>
                              setState(() => _status = value!),
                          validator: (value) =>
                              value == null ? "Please select a status" : null,
                        ),
                        SizedBox(height: 20),
                        ElevatedButton(
                          onPressed: _isLoading ? null : _submitForm,
                          style: ElevatedButton.styleFrom(
                            backgroundColor:
                                const Color.fromARGB(255, 72, 16, 61),
                            padding: EdgeInsets.symmetric(
                                horizontal: 30, vertical: 20),
                            shape: RoundedRectangleBorder(
                                borderRadius: BorderRadius.circular(15)),
                          ),
                          child: Text(
                            "Save Changes",
                            style: TextStyle(fontSize: 18, color: Colors.white),
                          ),
                        ),
                      ],
                    ),
            ],
          ),
        ),
      ),
    );
  }
}
