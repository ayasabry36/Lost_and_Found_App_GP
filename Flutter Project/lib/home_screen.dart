import 'dart:convert';
import 'dart:io';
import 'package:flutter/material.dart';
import 'package:http/io_client.dart';
import 'package:shared_preferences/shared_preferences.dart';
import 'package:intl/intl.dart';

import 'add_item_screen.dart';
import 'user_profile_screen.dart';
import 'edit_item.dart';
import 'notifications_screen.dart';
import 'chat_screen.dart';
import 'package:testuser/config.dart';

class HomeScreen extends StatefulWidget {
  const HomeScreen({super.key});

  @override
  _HomeScreenState createState() => _HomeScreenState();
}

class _HomeScreenState extends State<HomeScreen> {
  late String baseUri;
  List<Map<String, dynamic>> userItems = [];
  bool isLoading = true;
  int _currentIndex = 0;
  String? profileImageUrl;

String getFullImageUrl(String? imagePath) {
  if (imagePath == null || imagePath.isEmpty) return '';
  
  // إذا كان URL مكتمل، استخدمه مباشرة
  if (imagePath.startsWith('http://') || imagePath.startsWith('https://')) {
    return imagePath;
  }
  
  // إذا كان path نسبي، أضف الـ base URL
  return "${AppConfig.ip}$imagePath";
}

  @override
  void initState() {
    super.initState();
    setBaseUri();
    _loadUserData();
  }

  void setBaseUri() {
    baseUri = Platform.isAndroid || Platform.isIOS
        ? "${AppConfig.ip}/api/items"
        : "http://localhost:5000/api/items";
  }

  String getFullProfileImageUrl(String? imagePath) {
    if (imagePath == null || imagePath.isEmpty) return '';
    return imagePath.startsWith('http')
        ? imagePath
        : "${AppConfig.ip}$imagePath";
  }

 Future<void> _loadUserData() async {
  final prefs = await SharedPreferences.getInstance();
  final token = prefs.getString('token');
  final imageUrl = prefs.getString('profileImageUrl');

  if (token == null) {
    _showSnackBar("Not authenticated");
    return;
  }

  setState(() {
    profileImageUrl = getFullProfileImageUrl(imageUrl);
  });

  try {
    print('Loading items from: $baseUri'); // للتشخيص
    
    final response = await _createHttpClient().get(
      Uri.parse(baseUri),
      headers: {"Authorization": "Bearer $token"},
    );

    print('Response status: ${response.statusCode}'); // للتشخيص
    print('Response body: ${response.body}'); // للتشخيص

    if (response.statusCode == 200) {
      final decodedResponse = json.decode(response.body);
      final items = (decodedResponse['\$values'] ?? decodedResponse) as List;
      
      // طباعة معلومات الصور للتشخيص
      for (var item in items) {
        if (item['photoURL'] != null && item['photoURL'].isNotEmpty) {
          final fullUrl = getFullProfileImageUrl(item['photoURL']);
          print('Item ${item['itemId']} - Original URL: ${item['photoURL']}');
          print('Item ${item['itemId']} - Full URL: $fullUrl');
        }
      }
      
      setState(() {
        userItems = items.map((e) => Map<String, dynamic>.from(e)).toList();
        isLoading = false;
      });
    } else {
      print('Failed to load items: ${response.statusCode} - ${response.body}');
      _showSnackBar('❌ Failed to load items');
    }
  } catch (e) {
    print('Error loading items: $e');
    _showSnackBar('⚠️ Error loading items: $e');
  }
}

// أضف هذه الدالة للتحقق من صحة URL
Future<bool> checkImageUrl(String url) async {
  try {
    final response = await _createHttpClient().head(Uri.parse(url));
    return response.statusCode == 200;
  } catch (e) {
    print('Error checking image URL: $e');
    return false;
  }
}

  Future<void> _deleteItem(int itemId) async {
    final prefs = await SharedPreferences.getInstance();
    final token = prefs.getString('token');
    if (token == null) return;

    try {
  final response = await _createHttpClient().delete(
    Uri.parse("$baseUri/$itemId"),
    headers: {"Authorization": "Bearer $token"},
  );

  print('Status code: ${response.statusCode}');
  print('Response body: ${response.body}');

  if (response.statusCode == 204) {
    _showSnackBar('✅ Item deleted');
    _loadUserData();
  } else {
    _showSnackBar('❌ Could not delete item: ${response.body}');
  }
} catch (e) {
  _showSnackBar('⚠️ Error: $e');
}

  }

IOClient _createHttpClient() {
  final client = HttpClient();
  client.badCertificateCallback = (_, __, ___) => true;
  
  // إضافة timeout للصور
  client.connectionTimeout = const Duration(seconds: 10);
  client.idleTimeout = const Duration(seconds: 30);
  
  return IOClient(client);
}
  void _showSnackBar(String message) {
    ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(message)));
  }

  String _formatDateTime(String? dateTimeStr) {
  if (dateTimeStr == null || dateTimeStr.isEmpty) return 'N/A';
  final dateTime = DateTime.tryParse(dateTimeStr);
  return dateTime != null
      ? DateFormat('dd/MM/yyyy hh:mm a').format(dateTime)  // ⬅️ 12 ساعة بصيغة AM/PM
      : 'Invalid';
}

  Color _getStatusColor(String status) {
    switch (status.toLowerCase()) {
      case 'lost':
        return Colors.red;
      case 'found':
        return Colors.green;
      default:
        return Colors.grey;
    }
  }

  Color _getMatchStatusColor(String matchStatus) {
    switch (matchStatus.toLowerCase()) {
      case 'matched':
        return Colors.blue;
      case 'in processing':
        return Colors.orange;
      default:
        return Colors.grey;
    }
  }

  IconData _getMatchStatusIcon(String matchStatus) {
    switch (matchStatus.toLowerCase()) {
      case 'matched':
        return Icons.check_circle;
      case 'in processing':
        return Icons.hourglass_empty;
      default:
        return Icons.help_outline;
    }
  }

  Widget _buildMatchStatusCard(Map<String, dynamic> item) {
    final matchStatus = item['matchStatus'] ?? 'In Processing';
    final matchingPercentage = item['matchingPercentage'];
    final matchedUserName = item['matchedUserName'];
    final matchedItemStatus = item['matchedItemStatus'];

    return Container(
      margin: const EdgeInsets.only(top: 8),
      padding: const EdgeInsets.all(12),
      decoration: BoxDecoration(
        color: _getMatchStatusColor(matchStatus).withOpacity(0.1),
        borderRadius: BorderRadius.circular(10),
        border: Border.all(
          color: _getMatchStatusColor(matchStatus).withOpacity(0.3),
          width: 1,
        ),
      ),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Row(
            children: [
              Icon(
                _getMatchStatusIcon(matchStatus),
                color: _getMatchStatusColor(matchStatus),
                size: 20,
              ),
              const SizedBox(width: 8),
              Text(
                'Match Status: $matchStatus',
                style: TextStyle(
                  fontWeight: FontWeight.bold,
                  color: _getMatchStatusColor(matchStatus),
                  fontSize: 14,
                ),
              ),
            ],
          ),
          if (matchStatus == 'Matched' && matchingPercentage != null) ...[
            const SizedBox(height: 8),
            Container(
              padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 4),
              decoration: BoxDecoration(
                color: Colors.green.withOpacity(0.2),
                borderRadius: BorderRadius.circular(6),
              ),
              child: Text(
                '${matchingPercentage.toStringAsFixed(1)}% Match',
                style: const TextStyle(
                  color: Colors.green,
                  fontWeight: FontWeight.bold,
                  fontSize: 12,
                ),
              ),
            ),
            if (matchedUserName != null && matchedItemStatus != null) ...[
              const SizedBox(height: 6),
              Text(
                'Matched with: $matchedUserName\'s $matchedItemStatus item',
                style: const TextStyle(
                  fontSize: 12,
                  color: Colors.grey,
                ),
              ),
            ],
          ] else if (matchStatus == 'In Processing') ...[
            const SizedBox(height: 4),
            Text(
              'We are searching for matches...',
              style: TextStyle(
                fontSize: 12,
                color: Colors.orange[700],
                fontStyle: FontStyle.italic,
              ),
            ),
          ],
        ],
      ),
    );
  }

 Widget _buildItemCard(Map<String, dynamic> item) {
    final isLost = item['status'] == "Lost";
    final photoUrl = item['photoURL'] ?? '';

    return Card(
      margin: const EdgeInsets.symmetric(horizontal: 12, vertical: 8),
      shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(16)),
      elevation: 6,
      shadowColor: Colors.black.withOpacity(0.1),
      child: Container(
        decoration: BoxDecoration(
          borderRadius: BorderRadius.circular(16),
          gradient: LinearGradient(
            begin: Alignment.topLeft,
            end: Alignment.bottomRight,
            colors: [
              Colors.white,
              Colors.grey[50]!,
            ],
          ),
        ),
        child: Padding(
          padding: const EdgeInsets.all(16),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              // Header with date and menu
              Row(
                mainAxisAlignment: MainAxisAlignment.spaceBetween,
                children: [
                  // Upload Date - أكثر وضوحاً
                  Container(
                    padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 8),
                    decoration: BoxDecoration(
                      color: Colors.blue[50],
                      borderRadius: BorderRadius.circular(10),
                      border: Border.all(color: Colors.blue[200]!),
                    ),
                    child: Row(
                      mainAxisSize: MainAxisSize.min,
                      children: [
                        Icon(Icons.calendar_today, size: 16, color: Colors.blue[700]),
                        const SizedBox(width: 6),
                        Text(
                          _formatDateTime(item['uploadDate']),
                          style: TextStyle(
                            color: Colors.blue[700],
                            fontSize: 13,
                            fontWeight: FontWeight.bold,
                          ),
                        ),
                      ],
                    ),
                  ),
                  
                  // Menu button
                  PopupMenuButton<String>(
                    icon: const Icon(Icons.more_vert, color: Colors.grey),
                    onSelected: (value) {
                      if (value == 'edit') {
                        _editItem(item['itemId']);
                      } else {
                        _deleteItem(item['itemId']);
                      }
                    },
                    itemBuilder: (_) => const [
                      PopupMenuItem(value: 'edit', child: Text('Edit')),
                      PopupMenuItem(value: 'delete', child: Text('Delete')),
                    ],
                  ),
                ],
              ),
              
              const SizedBox(height: 16),
              
              // Item Information Box - العرض الكامل
              Container(
                width: double.infinity,
                padding: const EdgeInsets.all(16),
                decoration: BoxDecoration(
                  color: Colors.grey[50],
                  borderRadius: BorderRadius.circular(12),
                  border: Border.all(color: Colors.grey[200]!),
                ),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    // Item Title and Status in same line
                    Row(
                      children: [
                        Expanded(
                          child: Text(
                            item['subSubCategoryName'] ?? 'Unknown',
                            style: const TextStyle(
                              fontSize: 18,
                              fontWeight: FontWeight.bold,
                              color: Colors.black87,
                            ),
                          ),
                        ),
                        const SizedBox(width: 12),
                        Container(
                          padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 6),
                          decoration: BoxDecoration(
                            color: _getStatusColor(item['status'] ?? 'Unknown'),
                            borderRadius: BorderRadius.circular(20),
                          ),
                          child: Text(
                            "Status: ${item['status'] ?? 'Unknown'}",
                            style: const TextStyle(
                              color: Colors.white,
                              fontWeight: FontWeight.bold,
                              fontSize: 12,
                            ),
                          ),
                        ),
                      ],
                    ),
                    
                    // Custom Description
                    if ((item['customDescription'] ?? '').toString().trim().isNotEmpty) ...[
                      const SizedBox(height: 8),
                      Text(
                        "Description: ${item['customDescription']}",
                        style: TextStyle(
                          fontSize: 14,
                          color: const Color.fromARGB(255, 31, 30, 30),
                          fontStyle: FontStyle.normal,
                        ),
                      ),
                    ],
                    
                    const SizedBox(height: 12),
                    
                    // Categories and Color
                    Wrap(
                      spacing: 8,
                      runSpacing: 8,
                      children: [
                        _buildInfoChip(Icons.category, item['categoryName'] ?? 'N/A'),
                        _buildInfoChip(Icons.subdirectory_arrow_right, item['subCategoryName'] ?? 'N/A'),
                        _buildInfoChip(Icons.color_lens, item['color'] ?? 'N/A'),
                      ],
                    ),
                    
                    const SizedBox(height: 12),
                    
                    // Date Information
                    Container(
                      width: double.infinity,
                      padding: const EdgeInsets.all(12),
                      decoration: BoxDecoration(
                        color: Colors.white,
                        borderRadius: BorderRadius.circular(8),
                        border: Border.all(color: Colors.grey[300]!),
                      ),
                      child: Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                          if (isLost) ...[
                            _buildDateRow(Icons.timer, "Lost From", _formatDateTime(item['lostStartDateTime'])),
                            const SizedBox(height: 8),
                            _buildDateRow(Icons.timer_off, "Lost Until", _formatDateTime(item['lostEndDateTime'])),
                          ] else if (item['status'] == "Found") ...[
                            _buildDateRow(Icons.access_time, "Found At", _formatDateTime(item['foundDateTime'])),
                          ],
                        ],
                      ),
                    ),
                  ],
                ),
              ),
              
              const SizedBox(height: 16),
              
              // Photo - before match status
              if (photoUrl.isNotEmpty) ...[
                ClipRRect(
                  borderRadius: BorderRadius.circular(12),
                  child: Container(
                    decoration: BoxDecoration(
                      boxShadow: [
                        BoxShadow(
                          color: Colors.black.withOpacity(0.1),
                          spreadRadius: 1,
                          blurRadius: 5,
                          offset: const Offset(0, 2),
                        ),
                      ],
                    ),
                    child: Image.network(
                      photoUrl,
                      width: double.infinity,
                      height: 250,
                      fit: BoxFit.cover,
                      errorBuilder: (_, __, ___) => Container(
                        height: 250,
                        color: Colors.grey[200],
                        child: const Center(
                          child: Icon(Icons.broken_image, size: 50, color: Colors.grey),
                        ),
                      ),
                    ),
                  ),
                ),
                const SizedBox(height: 16),
              ],
              
              // Match Status Card
              _buildMatchStatusCard(item),
            ],
          ),
        ),
      ),
    );
  }
  
  Widget _buildInfoChip(IconData icon, String text) {
    return Container(
      padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 8),
      decoration: BoxDecoration(
        color: Colors.white,
        borderRadius: BorderRadius.circular(20),
        border: Border.all(color: Colors.grey[300]!),
        boxShadow: [
          BoxShadow(
            color: Colors.grey.withOpacity(0.1),
            spreadRadius: 1,
            blurRadius: 2,
            offset: const Offset(0, 1),
          ),
        ],
      ),
      child: Row(
        mainAxisSize: MainAxisSize.min,
        children: [
          Icon(icon, size: 16, color: Colors.grey[600]),
          const SizedBox(width: 6),
          Text(
            text,
            style: const TextStyle(
              fontSize: 13,
              color: Colors.black87,
              fontWeight: FontWeight.w500,
            ),
          ),
        ],
      ),
    );
  }

  Widget _buildDateRow(IconData icon, String label, String value) {
    return Row(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Icon(icon, size: 18, color: Colors.blue[700]),
        const SizedBox(width: 8),
        Expanded(
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Text(
                label,
                style: TextStyle(
                  fontSize: 13,
                  fontWeight: FontWeight.bold,
                  color: Colors.blue[700],
                ),
              ),
              const SizedBox(height: 2),
              Text(
                value,
                style: const TextStyle(
                  fontSize: 14,
                  color: Colors.black87,
                  fontWeight: FontWeight.w500,
                ),
              ),
            ],
          ),
        ),
      ],
    );
  }

  Future<void> _editItem(int itemId) async {
    final result = await Navigator.push(
      context,
      MaterialPageRoute(builder: (_) => EditItemPage(itemId: itemId)),
    );
    if (result == true) _loadUserData();
  }

  List<Widget> _pages() => [
        isLoading
            ? const Center(child: CircularProgressIndicator())
            : userItems.isEmpty
                ? Center(
                    child: Column(
                      mainAxisAlignment: MainAxisAlignment.center,
                      children: [
                        Icon(Icons.inventory_2_outlined, size: 80, color: Colors.grey[400]),
                        const SizedBox(height: 16),
                        Text(
                          "No items found.",
                          style: TextStyle(fontSize: 18, color: Colors.grey[600]),
                        ),
                        const SizedBox(height: 8),
                        Text(
                          "Add your first item using the + button",
                          style: TextStyle(fontSize: 14, color: Colors.grey[500]),
                        ),
                      ],
                    ),
                  )
                : RefreshIndicator(
                    onRefresh: _loadUserData,
                    child: ListView.builder(
                      padding: const EdgeInsets.symmetric(vertical: 8),
                      itemCount: userItems.length,
                      itemBuilder: (_, index) => _buildItemCard(userItems[index]),
                    ),
                  ),
        NotificationsScreen(),
        ChatScreen(),
        const UserProfileScreen(),
      ];

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      backgroundColor: Colors.grey[50],
      // appBar: AppBar(
      //   title: const Text(
      //     'Lost & Found',
      //     style: TextStyle(fontWeight: FontWeight.bold),
      //   ),
      //   backgroundColor: Colors.white,
      //   foregroundColor: Colors.black87,
      //   elevation: 0,
      //   actions: [
      //     if (profileImageUrl != null && profileImageUrl!.isNotEmpty)
      //       Padding(
      //         padding: const EdgeInsets.only(right: 12),
      //         child: CircleAvatar(
      //           backgroundImage: NetworkImage(profileImageUrl!),
      //           backgroundColor: Colors.grey[300],
      //           onBackgroundImageError: (_, __) => const Icon(Icons.error),
      //         ),
      //       ),
      //   ],
      // ),
      body: _pages()[_currentIndex],
      floatingActionButton: _currentIndex == 0
          ? FloatingActionButton(
              onPressed: () async {
                final result = await Navigator.push(
                  context,
                  MaterialPageRoute(builder: (_) => AddItemScreen()),
                );
                if (result == true) _loadUserData();
              },
              backgroundColor: Colors.deepPurple,
              child: const Icon(Icons.add,color: Colors.white,size: 30,),
            )
          : null,
      bottomNavigationBar: BottomNavigationBar(
        currentIndex: _currentIndex,
        onTap: (index) => setState(() => _currentIndex = index),
        selectedItemColor: Colors.deepPurple,
        unselectedItemColor: Colors.grey,
        type: BottomNavigationBarType.fixed,
        backgroundColor: Colors.white,
        elevation: 8,
        items: [
          const BottomNavigationBarItem(icon: Icon(Icons.home), label: "Home"),
          const BottomNavigationBarItem(icon: Icon(Icons.notifications), label: "Notifications"),
          const BottomNavigationBarItem(icon: Icon(Icons.chat), label: "Chat"),
          BottomNavigationBarItem(
            icon: profileImageUrl != null && profileImageUrl!.isNotEmpty
                ? CircleAvatar(
                    radius: 12,
                    backgroundImage: NetworkImage(profileImageUrl!),
                    backgroundColor: Colors.transparent,
                  )
                : const Icon(Icons.person),
            label: "Profile",
          ),
        ],
      ),
    );
  }
}
