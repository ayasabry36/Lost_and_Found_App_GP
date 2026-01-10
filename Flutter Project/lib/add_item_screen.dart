import 'dart:convert';
import 'dart:io';
import 'package:flutter/material.dart';
import 'package:http/io_client.dart';
import 'package:http/http.dart' as http;
import 'package:shared_preferences/shared_preferences.dart';
import 'package:image_picker/image_picker.dart';
import 'package:path/path.dart' as path;
import 'package:image/image.dart' as img;
import 'package:testuser/config.dart';

class AddItemScreen extends StatefulWidget {
  @override
  _AddItemScreenState createState() => _AddItemScreenState();
}

class _AddItemScreenState extends State<AddItemScreen> {
  final _formKey = GlobalKey<FormState>();
  final _descriptionController = TextEditingController();
  final _locationController = TextEditingController();
  final _customDescriptionController = TextEditingController();
  final _customColorController = TextEditingController();
  final _customSubCategoryController = TextEditingController();
  final _customSubSubCategoryController = TextEditingController();

  List<Map<String, dynamic>> _selectedLocations = [];

  DateTime? _lostStartDateTime, _lostEndDateTime, _foundDateTime;
  TimeOfDay? _lostStartTime, _lostEndTime, _foundTime;

  String _status = "Lost";
  int? _selectedCategory, _selectedSubCategory, _selectedSubSubCategory;
  String? _selectedColor;
  bool _isLoading = false;
  List<Map<String, dynamic>> _categories = [], _subCategories = [], _subSubCategories = [];
  File? _image;
  String? _uploadedImageUrl;
  late String baseUri;

  final List<String> _colors = ["Red", "Green", "Blue", "Yellow", "Black", "White", "Orange", "Purple","Pink", "Brown", "Gray", "Cyan"
  , "Magenta","LightRed","LightBlue", "LightGreen", "LightYellow", "LightGray", "LightCyan", "LightMagenta", "LightPink",
 "DarkRed", "DarkBlue", "DarkGreen", "DarkYellow", "DarkGray", "DarkCyan", "DarkMagenta", "DarkBrown",
 "Silver", "Gold", "Bronze",
 "PastelRed", "PastelBlue", "PastelGreen", "PastelYellow", "PastelPurple", "PastelPink",
 "Olive", "Teal", "Maroon", "Navy", "Coral", "Indigo", "Turquoise",
 "Sand", "Beige", "Khaki", "Copper",
 "NeonRed", "NeonBlue", "NeonGreen", "NeonYellow", "NeonPink", "NeonOrange", "Other"];

  @override
  void initState() {
    super.initState();
    baseUri = (Platform.isAndroid || Platform.isIOS) ? "${AppConfig.ip}/api" : "http://localhost:5000/api";
    _loadCategories();
  }

  Future<void> _loadCategories() async => _fetchAndSetData('$baseUri/Categories', _categories);

  Future<void> _fetchAndSetData(String url, List<Map<String, dynamic>> targetList) async {
    setState(() => _isLoading = true);
    try {
      final response = await IOClient(HttpClient()..badCertificateCallback = (_, __, ___) => true).get(Uri.parse(url));
      if (response.statusCode == 200) {
        final values = jsonDecode(response.body)['\$values'] ?? [];
        setState(() {
          targetList..clear()..addAll(List<Map<String, dynamic>>.from(values));
        });
      } else {
        _showSnackBar("Failed to load data");
      }
    } catch (_) {
      _showSnackBar("Error loading data");
    } finally {
      setState(() => _isLoading = false);
    }
  }

  Future<void> _pickDateTime({required bool isStartDate, required bool isLost}) async {
    final date = await showDatePicker(
      context: context,
      initialDate: DateTime.now(),
      firstDate: DateTime(2000),
      lastDate: DateTime(2100),
    );

    if (date != null) {
      final time = await showTimePicker(
        context: context,
        initialTime: TimeOfDay.now(),
      );

      if (time != null) {
        final combinedDateTime = DateTime(
          date.year,
          date.month,
          date.day,
          time.hour,
          time.minute,
        );

        setState(() {
          if (isLost) {
            if (isStartDate) {
              _lostStartDateTime = combinedDateTime;
              _lostStartTime = time;
            } else {
              _lostEndDateTime = combinedDateTime;
              _lostEndTime = time;
            }
          } else {
            _foundDateTime = combinedDateTime;
            _foundTime = time;
          }
        });
      }
    }
  }

  Future<void> _pickAndUploadImage(ImageSource source) async {
    try {
      final pickedFile = await ImagePicker().pickImage(source: source);
      if (pickedFile == null) {
        print("No image selected");
        return;
      }

      setState(() {
        _image = File(pickedFile.path);
      });

      print("Image selected: ${_image!.path}");

      await _compressAndUploadImage();
    } catch (e) {
      print("Error picking image: $e");
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text("Error picking image")),
      );
    }
  }

  Future<void> _compressAndUploadImage() async {
    if (_image == null) return;

    try {
      final bytes = await _image!.readAsBytes();
      img.Image? image = img.decodeImage(bytes);
      if (image == null) return;

      img.Image smallerImage = img.copyResize(image, width: 800);
      final compressedBytes = img.encodeJpg(smallerImage, quality: 80);
      final compressedFile = File(_image!.path)..writeAsBytesSync(compressedBytes);

      setState(() {
        _image = compressedFile;
      });

      print("Image compressed successfully");
      await _uploadImage();
    } catch (e) {
      print("Error compressing image: $e");
    }
  }

  Future<void> _uploadImage() async {
    if (_image == null) return;
    var request = http.MultipartRequest('POST', Uri.parse('$baseUri/ImageUpload/upload'));
    request.files.add(await http.MultipartFile.fromPath(
      'file',
      _image!.path,
      filename: path.basename(_image!.path),
    ));
    var response = await request.send();
    if (response.statusCode == 200) {
      var responseData = await response.stream.bytesToString();
      setState(() {
        _uploadedImageUrl = responseData;
      });
    } else {
      print("Failed to upload image");
    }
  }

  Future<void> _submitForm() async {
    if (!_formKey.currentState!.validate()) return;
    setState(() => _isLoading = true);

    final prefs = await SharedPreferences.getInstance();
    final token = prefs.getString('token');
    if (token == null) {
      _showSnackBar("Please login first.");
      setState(() => _isLoading = false);
      return;
    }

    if (_selectedSubSubCategory == null) {
      _showSnackBar("Please select a SubSubCategory.");
      setState(() => _isLoading = false);
      return;
    }

    if (_selectedSubSubCategoryName() == "Other" && _customSubSubCategoryController.text.trim().isEmpty) {
      _showSnackBar("Please provide a custom sub-sub-category name for 'Other' category.");
      setState(() => _isLoading = false);
      return;
    }

    if (_selectedSubCategoryName() == "Other" && _customSubCategoryController.text.trim().isEmpty) {
      _showSnackBar("Please provide a custom sub-category name for 'Other' category.");
      setState(() => _isLoading = false);
      return;
    }

    if (_selectedColor == "Other" && _customColorController.text.trim().isEmpty) {
      _showSnackBar("Please provide a custom color name for 'Other' color.");
      setState(() => _isLoading = false);
      return;
    }

    final itemData = {
      "photoURL": _uploadedImageUrl,
      "status": _status,
      "color": _selectedColor == "Other" ? _customColorController.text.trim() : _selectedColor,
      "customColor": _selectedColor == "Other" ? _customColorController.text.trim() : null,
      
      "customSubSubCategory": _selectedSubSubCategoryName() == "Other" ? _customSubSubCategoryController.text.trim() : null,
      "uploadDate": DateTime.now().toIso8601String(),
      "FoundDateTime": _status == "Found" ? _foundDateTime?.toIso8601String() : null,
      "LostStartDateTime": _status == "Lost" ? _lostStartDateTime?.toIso8601String() : null,
      "LostEndDateTime": _status == "Lost" ? _lostEndDateTime?.toIso8601String() : null,
      "subSubCategoryId": _selectedSubSubCategory,
      "customDescription": _customDescriptionController.text.trim(),
    };

    try {
      final response = await IOClient(HttpClient()..badCertificateCallback = (_, __, ___) => true).post(
        Uri.parse('$baseUri/items'),
        headers: {
          "Content-Type": "application/json",
          "Authorization": "Bearer $token",
        },
        body: jsonEncode(itemData),
      );

      if (response.statusCode == 201) {
        final responseBody = jsonDecode(response.body);
        final itemId = responseBody['itemId'];
        print("Item saved with ID: $itemId");

        await _sendMarkers(itemId);
        _showSnackBar("Item added successfully!");
        Navigator.pop(context, true);
      } else {
        final responseBody = jsonDecode(response.body);
        _showSnackBar(responseBody['message'] ?? "Failed to add item. Status: ${response.statusCode}");
      }
    } catch (e) {
      _showSnackBar("Submission error: ${e.toString()}");
    } finally {
      setState(() => _isLoading = false);
    }
  }
  
  String? _selectedSubSubCategoryName() => _subSubCategories.firstWhere(
        (e) => e['subSubCategoryId'] == _selectedSubSubCategory,
        orElse: () => {'subSubCatName': null},
      )['subSubCatName'];

  String? _selectedSubCategoryName() => _subCategories.firstWhere(
        (e) => e['subCategoryId'] == _selectedSubCategory,
        orElse: () => {'subCatName': null},
      )['subCatName'];

  void _showSnackBar(String message) => ScaffoldMessenger.of(context).showSnackBar(
    SnackBar(
      content: Text(message),
      backgroundColor: Theme.of(context).primaryColor,
      behavior: SnackBarBehavior.floating,
      shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(12)),
    )
  );

  List<String> _getDescriptionTips() {
    if (_status == "Lost") {
      return [
        "• Describe the exact appearance (size, shape, texture)",
        "• Mention distinctive features or damages",
        "• Include brand name or model if applicable",
        "• Note what you were doing when you lost it",
        "• Mention any personal or sentimental value"
      ];
    } else {
      return [
        "• Describe the condition when you found it",
        "• Mention the exact location where you found it",
        "• Note the time and circumstances of finding",
        "• Describe any identifying marks or features",
        "• Mention if it was with other items"
      ];
    }
  }

  String _getImageHelperText() {
    if (_status == "Lost") {
      return "💡 Add a clear photo of the lost item if you have one, or a similar item for reference";
    } else {
      return "💡 Add a clear photo of the found item to help the owner identify it";
    }
  }

  String _getLocationHelperText() {
    if (_status == "Lost") {
      return "💡 Mark the area where you last remember having the item or suspect you lost it";
    } else {
      return "💡 Mark the exact location where you found the item";
    }
  }

  String _getTimingHelperText() {
    if (_status == "Lost") {
      return "💡 Provide the time range when you think you lost the item to help narrow down the search";
    } else {
      return "💡 Specify when you found the item to help verify ownership with the real owner";
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      backgroundColor: Colors.grey[50],
      appBar: AppBar(
        title: Row(
          children: [
            Icon(Icons.add_circle_outline, size: 28),
            SizedBox(width: 12),
            Text(
              "Add New Post",
              style: TextStyle(fontWeight: FontWeight.w600, fontSize: 20),
            )
          ],
        ),
        backgroundColor: Color.fromARGB(255, 72, 16, 61),
        foregroundColor: Colors.white,
        elevation: 0,
        centerTitle: false,
      ),
      body: _isLoading 
        ? Center(
            child: Column(
              mainAxisAlignment: MainAxisAlignment.center,
              children: [
                CircularProgressIndicator(
                  valueColor: AlwaysStoppedAnimation<Color>(Color.fromARGB(255, 72, 16, 61)),
                ),
                SizedBox(height: 16),
                Text("Loading...", style: TextStyle(color: Colors.grey[600])),
              ],
            ),
          )
        : SingleChildScrollView(
            physics: BouncingScrollPhysics(),
            child: Padding(
              padding: const EdgeInsets.all(20.0),
              child: Form(
                key: _formKey,
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    // القسم الأول: حالة العنصر (Lost/Found)
                    _buildSectionCard(
                      title: "Item Status",
                      icon: Icons.flag,
                      children: [
                        _buildDropdownField(
                          "Status", 
                          _status, 
                          ["Lost", "Found"].map((s) => {"label": s}).toList(), 
                          (val) => setState(() => _status = val),
                          Icons.flag
                        ),
                      ],
                    ),
                    
                    SizedBox(height: 24),
                    
                    // القسم الثاني: الوصف مع النصائح
                    _buildSectionCard(
                      title: "Description",
                      icon: Icons.description,
                      children: [
                        _buildTextField("Description", _customDescriptionController, Icons.description, isRequired: true),
                        SizedBox(height: 12),
                        Container(
                          padding: EdgeInsets.all(12),
                          decoration: BoxDecoration(
                            color: Colors.blue[50],
                            borderRadius: BorderRadius.circular(8),
                            border: Border.all(color: Colors.blue[200]!, width: 1),
                          ),
                          child: Column(
                            crossAxisAlignment: CrossAxisAlignment.start,
                            children: [
                              Text(
                                "💡 Description Tips:",
                                style: TextStyle(
                                  fontWeight: FontWeight.w600,
                                  color: Colors.blue[800],
                                  fontSize: 14,
                                ),
                              ),
                              SizedBox(height: 8),
                              ..._getDescriptionTips().map((tip) => Padding(
                                padding: EdgeInsets.only(bottom: 4),
                                child: Text(
                                  tip,
                                  style: TextStyle(
                                    color: Colors.blue[700],
                                    fontSize: 13,
                                    height: 1.4,
                                  ),
                                ),
                              )).toList(),
                            ],
                          ),
                        ),
                      ],
                    ),
                    
                    SizedBox(height: 24),
                    
                    // القسم الثالث: تصنيف العنصر
                    _buildSectionCard(
                      title: "Category",
                      icon: Icons.category,
                      children: [
                        _buildDropdownField(
                          "Main Category", 
                          _selectedCategory, 
                          _categories, 
                          _onCategoryChanged,
                          Icons.widgets
                        ),
                        if (_subCategories.isNotEmpty) ...[
                          SizedBox(height: 16),
                          Divider(color: Colors.grey[300], thickness: 1),
                          SizedBox(height: 16),
                          _buildDropdownField(
                            "Sub Category", 
                            _selectedSubCategory, 
                            _subCategories, 
                            _onSubCategoryChanged,
                            Icons.assignment
                          ),
                        ],
                        if (_selectedSubCategoryName() == "Other") ...[
                          SizedBox(height: 16),
                          _buildTextField("Custom Sub Category", _customSubCategoryController, Icons.edit_note),
                        ],
                        if (_subCategories.isNotEmpty && _selectedSubCategory != null && _subSubCategories.isNotEmpty) ...[
                          SizedBox(height: 16),
                          Divider(color: Colors.grey[300], thickness: 1),
                          SizedBox(height: 16),
                          _buildDropdownField(
                            "Sub Sub Category",
                            _selectedSubSubCategory,
                            _subSubCategories,
                            (val) {
                              setState(() {
                                _selectedSubSubCategory = val;
                                if (_selectedSubSubCategoryName() != "Other") {
                                  _customSubSubCategoryController.clear();
                                }
                              });
                            },
                            Icons.label
                          ),
                        ],
                        if (_selectedSubSubCategoryName() == "Other") ...[
                          SizedBox(height: 16),
                          _buildTextField("Custom Sub Sub Category", _customSubSubCategoryController, Icons.edit_note),
                        ],
                      ],
                    ),
                    
                    SizedBox(height: 24),
                    
                    // القسم الرابع: اللون
                    _buildSectionCard(
                      title: "Color Information",
                      icon: Icons.palette,
                      children: [
                        _buildDropdownField(
                          "Color", 
                          _selectedColor, 
                          _colors.map((color) => {"label": color}).toList(), 
                          (val) => setState(() {
                            _selectedColor = val;
                            if (val != "Other") {
                              _customColorController.clear();
                            }
                          }),
                          Icons.palette
                        ),
                        if (_selectedColor == "Other") ...[
                          SizedBox(height: 16),
                          Divider(color: Colors.grey[300], thickness: 1),
                          SizedBox(height: 16),
                          _buildTextField("Custom Color", _customColorController, Icons.color_lens),
                        ],
                      ],
                    ),
                    
                    SizedBox(height: 24),
                    
                    // القسم الخامس: الموقع
                    _buildSectionCard(
                      title: "Location",
                      icon: Icons.location_on,
                      children: [
                        Container(
                          width: double.infinity,
                          child: ElevatedButton.icon(
                            onPressed: () async {
                              final result = await Navigator.pushNamed(context, '/map');
                              if (result != null && result is List) {
                                setState(() {
                                  _selectedLocations = List<Map<String, dynamic>>.from(result);
                                });
                                _showSnackBar("Selected ${_selectedLocations.length} Locations");
                              }
                            },
                            icon: Icon(Icons.location_on, color: Colors.white),
                            label: Text(
                              _selectedLocations.isEmpty
                                ? "Select Location"
                                : "Selected ${_selectedLocations.length} Locations",
                              style: TextStyle(color: Colors.white, fontSize: 16),
                            ),
                            style: ElevatedButton.styleFrom(
                              backgroundColor: Color.fromARGB(255, 72, 16, 61),
                              padding: EdgeInsets.symmetric(vertical: 16),
                              shape: RoundedRectangleBorder(
                                borderRadius: BorderRadius.circular(12),
                              ),
                              elevation: 2,
                            ),
                          ),
                        ),
                        SizedBox(height: 12),
                        Container(
                          padding: EdgeInsets.all(12),
                          decoration: BoxDecoration(
                            color: Colors.green[50],
                            borderRadius: BorderRadius.circular(8),
                            border: Border.all(color: Colors.green[200]!, width: 1),
                          ),
                          child: Text(
                            _getLocationHelperText(),
                            style: TextStyle(
                              color: Colors.green[700],
                              fontSize: 13,
                              height: 1.4,
                            ),
                          ),
                        ),
                      ],
                    ),
                    
                    SizedBox(height: 24),
                    
                    // القسم السادس: التوقيت
                    _buildSectionCard(
                      title: "Timing Information",
                      icon: Icons.access_time,
                      children: [
                        if (_status == "Lost") ...[
                          _buildDateTimePicker(
                            "Lost Start Date and Time", 
                            _lostStartDateTime, 
                            _lostStartTime, 
                            () => _pickDateTime(isStartDate: true, isLost: true)
                          ),
                          SizedBox(height: 16),
                          Divider(color: Colors.grey[300], thickness: 1),
                          SizedBox(height: 16),
                          _buildDateTimePicker(
                            "Lost End Date and Time", 
                            _lostEndDateTime, 
                            _lostEndTime, 
                            () => _pickDateTime(isStartDate: false, isLost: true)
                          ),
                        ],
                        if (_status == "Found") 
                          _buildDateTimePicker(
                            "Found Date and Time", 
                            _foundDateTime, 
                            _foundTime, 
                            () => _pickDateTime(isStartDate: true, isLost: false)
                          ),
                        SizedBox(height: 12),
                        Container(
                          padding: EdgeInsets.all(12),
                          decoration: BoxDecoration(
                            color: Colors.orange[50],
                            borderRadius: BorderRadius.circular(8),
                            border: Border.all(color: Colors.orange[200]!, width: 1),
                          ),
                          child: Text(
                            _getTimingHelperText(),
                            style: TextStyle(
                              color: Colors.orange[700],
                              fontSize: 13,
                              height: 1.4,
                            ),
                          ),
                        ),
                      ],
                    ),
                    
                    SizedBox(height: 24),
                    
                    // القسم السابع: الصورة
                    _buildSectionCard(
                      title: "Item Image",
                      icon: Icons.photo_camera,
                      children: [
                        Container(
                          width: double.infinity,
                          height: 200,
                          decoration: BoxDecoration(
                            color: Colors.grey[100],
                            borderRadius: BorderRadius.circular(12),
                            border: Border.all(color: Colors.grey[300]!),
                          ),
                          child: _image != null 
                            ? ClipRRect(
                                borderRadius: BorderRadius.circular(12),
                                child: Image.file(
                                  _image!, 
                                  fit: BoxFit.cover,
                                  width: double.infinity,
                                ),
                              )
                            : Column(
                                mainAxisAlignment: MainAxisAlignment.center,
                                children: [
                                  Icon(Icons.add_photo_alternate, 
                                    size: 48, 
                                    color: Colors.grey[400]
                                  ),
                                  SizedBox(height: 8),
                                  Text(
                                    "Select an image for the item",
                                    style: TextStyle(
                                      color: Colors.grey[600],
                                      fontSize: 16,
                                    ),
                                  ),
                                ],
                              ),
                        ),
                        SizedBox(height: 16),
                        Row(
                          children: [
                            Expanded(
                              child: ElevatedButton.icon(
                                onPressed: () => _pickAndUploadImage(ImageSource.gallery),
                                icon: Icon(Icons.photo_library, color: Colors.white),
                                label: Text("Gallery", style: TextStyle(color: Colors.white)),
                                style: ElevatedButton.styleFrom(
                                  backgroundColor: Colors.blue,
                                  padding: EdgeInsets.symmetric(vertical: 14),
                                  shape: RoundedRectangleBorder(
                                    borderRadius: BorderRadius.circular(10),
                                  ),
                                ),
                              ),
                            ),
                            SizedBox(width: 12),
                            Expanded(
                              child: ElevatedButton.icon(
                                onPressed: () => _pickAndUploadImage(ImageSource.camera),
                                icon: Icon(Icons.camera_alt, color: Colors.white),
                                label: Text("Camera", style: TextStyle(color: Colors.white)),
                                style: ElevatedButton.styleFrom(
                                  backgroundColor: Colors.green,
                                  padding: EdgeInsets.symmetric(vertical: 14),
                                  shape: RoundedRectangleBorder(
                                    borderRadius: BorderRadius.circular(10),
                                  ),
                                ),
                              ),
                            ),
                          ],
                        ),
                        SizedBox(height: 12),
                        Container(
                          padding: EdgeInsets.all(12),
                          decoration: BoxDecoration(
                            color: Colors.purple[50],
                            borderRadius: BorderRadius.circular(8),
                            border: Border.all(color: Colors.purple[200]!, width: 1),
                          ),
                          child: Text(
                            _getImageHelperText(),
                            style: TextStyle(
                              color: Colors.purple[700],
                              fontSize: 13,
                              height: 1.4,
                            ),
                          ),
                        ),
                      ],
                    ),
                    
                    SizedBox(height: 32),
                    
                    // زر الإرسال
                    Container(
                      width: double.infinity,
                      child: ElevatedButton.icon(
                        onPressed: _submitForm,
                        icon: Icon(Icons.publish, color: Colors.white, size: 24),
                        label: Text(
                          "Publish Post",
                          style: TextStyle(
                            color: Colors.white, 
                            fontSize: 18,
                            fontWeight: FontWeight.bold,
                          ),
                        ),
                        style: ElevatedButton.styleFrom(
                          backgroundColor: Color.fromARGB(255, 72, 16, 61),
                          padding: EdgeInsets.symmetric(vertical: 18),
                          shape: RoundedRectangleBorder(
                            borderRadius: BorderRadius.circular(15),
                          ),
                          elevation: 4,
                        ),
                      ),
                    ),
                    
                    SizedBox(height: 20),
                  ],
                ),
              ),
            ),
          ),
    );
  }

  Widget _buildSectionCard({
    required String title,
    required IconData icon,
    required List<Widget> children,
  }) {
    return Card(
      elevation: 3,
      shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(16)),
      color: Colors.white,
      child: Padding(
        padding: const EdgeInsets.all(20.0),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Row(
              children: [
                Container(
                  padding: EdgeInsets.all(8),
                  decoration: BoxDecoration(
                    color: Color.fromARGB(255, 72, 16, 61).withOpacity(0.1),
                    borderRadius: BorderRadius.circular(8),
                  ),
                  child: Icon(
                    icon, 
                    color: Color.fromARGB(255, 72, 16, 61),
                    size: 24,
                  ),
                ),
                SizedBox(width: 12),
                Text(
                  title,
                  style: TextStyle(
                    fontSize: 18,
                    fontWeight: FontWeight.bold,
                    color: Color.fromARGB(255, 72, 16, 61),
                  ),
                ),
              ],
            ),
            SizedBox(height: 20),
            ...children,
          ],
        ),
      ),
    );
  }

  Widget _buildDropdownField(
    String label, 
    dynamic value, 
    List<Map<String, dynamic>> items, 
    void Function(dynamic)? onChanged,
    IconData prefixIcon
  ) {
    return Container(
      decoration: BoxDecoration(
        borderRadius: BorderRadius.circular(12),
        boxShadow: [
          BoxShadow(
            color: Colors.grey.withOpacity(0.1),
            spreadRadius: 1,
            blurRadius: 5,
            offset: Offset(0, 2),
          ),
        ],
      ),
      child: DropdownButtonFormField<dynamic>(
        value: value,
        decoration: InputDecoration(
          labelText: label,
          prefixIcon: Icon(prefixIcon, color: Color.fromARGB(255, 72, 16, 61)),
          border: OutlineInputBorder(
            borderRadius: BorderRadius.circular(12),
            borderSide: BorderSide.none,
          ),
          fillColor: Colors.white,
          filled: true,
          contentPadding: EdgeInsets.symmetric(horizontal: 16, vertical: 16),
        ),
        items: items.map((item) => DropdownMenuItem(
              value: item['label'] ?? item['categoryId'] ?? item['subCategoryId'] ?? item['subSubCategoryId'],
              child: Text(
                item['label'] ?? item['catName'] ?? item['subCatName'] ?? item['subSubCatName'] ?? '',
                style: TextStyle(fontSize: 16),
              ),
            )).toList(),
        onChanged: onChanged,
        validator: (value) => value == null ? "Select $label" : null,
        dropdownColor: Colors.white,
        iconEnabledColor: Color.fromARGB(255, 72, 16, 61),
      ),
    );
  }

  Widget _buildTextField(String label, TextEditingController controller, IconData icon, {bool isRequired = false}) {
    return Container(
      decoration: BoxDecoration(
        borderRadius: BorderRadius.circular(12),
        boxShadow: [
          BoxShadow(
            color: Colors.grey.withOpacity(0.1),
            spreadRadius: 1,
            blurRadius: 5,
            offset: Offset(0, 2),
          ),
        ],
      ),
      child: TextFormField(
        controller: controller,
        decoration: InputDecoration(
          labelText: label + (isRequired ? " *" : ""),
          prefixIcon: Icon(icon, color: Color.fromARGB(255, 72, 16, 61)),
          border: OutlineInputBorder(
            borderRadius: BorderRadius.circular(12),
            borderSide: BorderSide.none,
          ),
          fillColor: Colors.white,
          filled: true,
          contentPadding: EdgeInsets.symmetric(horizontal: 16, vertical: 16),
        ),
        validator: isRequired 
          ? (value) => value!.trim().isEmpty ? "Please enter $label" : null
          : null,
        maxLines: label.toLowerCase().contains('description') ? 3 : 1,
      ),
    );
  }

  Widget _buildDateTimePicker(String label, DateTime? date, TimeOfDay? time, VoidCallback onTap) {
    final dateText = date != null ? "${date.year}-${date.month.toString().padLeft(2, '0')}-${date.day.toString().padLeft(2, '0')}" : "Select Date";
    final timeText = time != null ? time.format(context) : "Select Time";

    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Text(
          label, 
          style: TextStyle(
            fontWeight: FontWeight.w600, 
            fontSize: 16,
            color: Colors.grey[700],
          )
        ),
        SizedBox(height: 12),
        Container(
          decoration: BoxDecoration(
            color: Colors.grey[50],
            borderRadius: BorderRadius.circular(12),
            border: Border.all(color: Colors.grey[300]!),
          ),
          child: InkWell(
            onTap: onTap,
            borderRadius: BorderRadius.circular(12),
            child: Padding(
              padding: EdgeInsets.all(16),
              child: Row(
                children: [
                  Icon(Icons.calendar_today, color: Color.fromARGB(255, 72, 16, 61)),
                  SizedBox(width: 12),
                  Expanded(
                    child: Text(
                      dateText,
                      style: TextStyle(fontSize: 16),
                    ),
                  ),
                  SizedBox(width: 16),
                  Icon(Icons.access_time, color: Color.fromARGB(255, 72, 16, 61)),
                  SizedBox(width: 12),
                  Expanded(
                    child: Text(
                      timeText,
                      style: TextStyle(fontSize: 16),
                    ),
                  ),
                ],
              ),
            ),
          ),
        ),
      ],
    );
  }

  void _onCategoryChanged(dynamic value) {
    setState(() {
      _selectedCategory = value;
      _subCategories.clear();
      _subSubCategories.clear();
      _selectedSubCategory = null;
      _selectedSubSubCategory = null;
      _customSubCategoryController.clear();
      _customSubSubCategoryController.clear();
    });
    if (value != null) _loadSubCategories(value);
  }

  void _onSubCategoryChanged(dynamic value) {
    setState(() {
      _selectedSubCategory = value;
      _subSubCategories.clear();
      _selectedSubSubCategory = null;
      _customSubSubCategoryController.clear();
    });
    if (value != null) _loadSubSubCategories(value);
  }

  Future<void> _loadSubCategories(int categoryId) async {
    final category = _categories.firstWhere((cat) => cat['categoryId'] == categoryId, orElse: () => {});
    final subCategories = category['subCategories']?['\$values'] ?? [];
    setState(() => _subCategories..clear()..addAll(List<Map<String, dynamic>>.from(subCategories)));
  }

  Future<void> _loadSubSubCategories(int subCategoryId) async {
    final subCategory = _subCategories.firstWhere(
      (sub) => sub['subCategoryId'] == subCategoryId,
      orElse: () => {},
    );

    final subSubCategories = subCategory['subSubCategories']?['\$values'] ?? [];
    setState(() {
      _subSubCategories
        ..clear()
        ..addAll(List<Map<String, dynamic>>.from(subSubCategories));
    });
  }

  Future<void> _sendMarkers(int itemId) async {
    final token = (await SharedPreferences.getInstance()).getString('token');
    final markers = _selectedLocations.map((m) => {
      "latitude": m["latitude"],
      "longitude": m["longitude"],
      "itemId": itemId,
    }).toList();

    final response = await IOClient(HttpClient()..badCertificateCallback = (_, __, ___) => true).post(
      Uri.parse('$baseUri/markers/bulk'),
      headers: {
        "Content-Type": "application/json",
        "Authorization": "Bearer $token",
      },
      body: jsonEncode(markers),
    );

    if (response.statusCode == 200 || response.statusCode == 201) {
      print("Markers saved");
    } else {
      print("Failed to save markers: ${response.body}");
    }
  }
}