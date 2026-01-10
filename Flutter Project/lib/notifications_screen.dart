import 'dart:convert';
import 'dart:io';
import 'dart:math';
import 'package:flutter/material.dart';
import 'package:http/io_client.dart';
import 'package:shared_preferences/shared_preferences.dart';
import 'package:intl/intl.dart';
import 'package:flutter_local_notifications/flutter_local_notifications.dart';
import 'package:timezone/data/latest.dart' as tz;
import 'package:timezone/timezone.dart' as tz;
import 'package:testuser/config.dart';

class NotificationsScreen extends StatefulWidget {
  @override
  _NotificationsScreenState createState() => _NotificationsScreenState();
}

class _NotificationsScreenState extends State<NotificationsScreen> {
  late String baseUri;
  List<Map<String, dynamic>> userNotifications = [];
  bool isLoading = true;

  late FlutterLocalNotificationsPlugin flutterLocalNotificationsPlugin;

  @override
  void initState() {
    super.initState();
    flutterLocalNotificationsPlugin = FlutterLocalNotificationsPlugin();
    setBaseUri();
    _initializeNotifications().then((_) {
      _checkForNewNotifications();
      _loadNotifications();
    });
  }

  Future<void> _initializeNotifications() async {
    tz.initializeTimeZones();
    const androidInit = AndroidInitializationSettings('@mipmap/ic_launcher');
    final initSettings = InitializationSettings(android: androidInit);

    await flutterLocalNotificationsPlugin.initialize(
      initSettings,
      onDidReceiveNotificationResponse: (NotificationResponse response) async {
        final payload = response.payload;
        debugPrint("Notification clicked with payload: $payload");
      },
    );
  }

  void setBaseUri() {
    baseUri = Platform.isAndroid || Platform.isIOS
        ? "${AppConfig.ip}/api/FinalMatch"
        : "http://localhost:5000/api/FinalMatch";
  }

  Future<void> _loadNotifications() async {
    final prefs = await SharedPreferences.getInstance();
    final token = prefs.getString('token');
    if (token == null) {
      setState(() => isLoading = false);
      return;
    }

    try {
      setState(() => isLoading = true);
      final response = await _createHttpClient().get(
        Uri.parse("$baseUri/notifications/all"),
        headers: {
          "Authorization": "Bearer $token",
          "Content-Type": "application/json",
        },
      );

      if (response.statusCode == 200) {
        final decoded = json.decode(response.body);
        final List<dynamic> data = _extractListFromResponse(decoded);
        setState(() {
          userNotifications = data.map((e) => Map<String, dynamic>.from(e)).toList();
          isLoading = false;
        });
      } else {
        _showSnackBar('❌ Failed to load notifications');
        setState(() => isLoading = false);
      }
    } catch (e) {
      _showSnackBar('⚠️ Error: $e');
      setState(() => isLoading = false);
    }
  }

  Future<void> _checkForNewNotifications() async {
    final prefs = await SharedPreferences.getInstance();
    final token = prefs.getString('token');
    if (token == null) return;

    try {
      final response = await _createHttpClient().get(
        Uri.parse("$baseUri/notifications/new"),
        headers: {
          "Authorization": "Bearer $token",
          "Content-Type": "application/json",
        },
      );

      if (response.statusCode == 200) {
        final decoded = json.decode(response.body);
        final List<dynamic> data = _extractListFromResponse(decoded);

        for (var n in data) {
          final notification = Map<String, dynamic>.from(n);
          final int id = notification['notificationId'] ?? DateTime.now().millisecondsSinceEpoch;
          final safeId = (id <= 2147483647) ? id : Random().nextInt(2147483647);
          final message = notification['message'] ?? 'New notification';

          try {
            await _showLocalNotification(safeId, message);
          } catch (e) {
            debugPrint("❌ Error showing notification: $e");
          }

          await _markAsShown(id);
        }

        if (data.isNotEmpty) await _loadNotifications();
      }
    } catch (e) {
      debugPrint("Error checking notifications: $e");
    }
  }

  List<dynamic> _extractListFromResponse(dynamic decoded) {
    if (decoded is List) return decoded;
    if (decoded is Map && decoded.containsKey('\$values')) return decoded['\$values'];
    if (decoded is Map && decoded.containsKey('notifications')) return decoded['notifications'];
    return [];
  }

  Future<void> _showLocalNotification(int id, String message) async {
    const AndroidNotificationDetails androidDetails = AndroidNotificationDetails(
      'match_channel',
      'Match Notifications',
      importance: Importance.high,
      priority: Priority.high,
    );
    const NotificationDetails details = NotificationDetails(android: androidDetails);

    await flutterLocalNotificationsPlugin.show(
      id,
      '🔔 New Match Found!',
      message,
      details,
    );
  }

  Future<void> _markAsShown(int id) async {
    final prefs = await SharedPreferences.getInstance();
    final token = prefs.getString('token');
    if (token == null) return;

    await _createHttpClient().put(
      Uri.parse("$baseUri/notifications/$id/mark-shown"),
      headers: {"Authorization": "Bearer $token"},
    );
  }

  Future<void> _deleteNotification(int id) async {
    final prefs = await SharedPreferences.getInstance();
    final token = prefs.getString('token');
    if (token == null) return;

    final response = await _createHttpClient().delete(
      Uri.parse("$baseUri/notifications/$id"),
      headers: {
        "Authorization": "Bearer $token",
        "Content-Type": "application/json",
      },
    );
    if (response.statusCode == 204 || response.statusCode == 200) {
      setState(() => userNotifications.removeWhere((n) => n['notificationId'] == id));
      _showSnackBar("🗑️ Notification deleted.");
    }
  }

  IOClient _createHttpClient() {
    final client = HttpClient();
    client.badCertificateCallback = (_, __, ___) => true;
    return IOClient(client);
  }

  void _showSnackBar(String message) {
    if (!mounted) return;
    ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(message)));
  }

  // ✅ Updated chat navigation method
  void _startChatWithUser(dynamic userId) async {
    final prefs = await SharedPreferences.getInstance();
    final jwtToken = prefs.getString('token');
    final myUserId = prefs.getString('userId'); // Make sure it's stored at login

    if (jwtToken == null || myUserId == null) {
      _showSnackBar('⚠️ Unable to start chat. Please log in again.');
      return;
    }

    final userIdStr = userId.toString();
    Navigator.pushNamed(
      context,
      '/chat',
      arguments: {
        'userId': userIdStr,           // Receiver
        'currentUserId': myUserId,     // Sender
        'token': jwtToken,             // JWT for auth
      },
    );
  }

  Widget _buildNotificationCard(Map<String, dynamic> notification) {
    final dateTimeStr = notification['createdAt'] ?? '';
    final dateTime = DateTime.tryParse(dateTimeStr);
    final relatedUserId = notification['relatedUserId'];

    return Card(
      margin: const EdgeInsets.symmetric(horizontal: 16, vertical: 8),
      elevation: 3,
      shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(12)),
      child: ListTile(
        contentPadding: const EdgeInsets.all(16),
        title: Text(
          notification['message'] ?? 'No message',
          style: const TextStyle(fontSize: 16, fontWeight: FontWeight.w500),
        ),
        subtitle: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            const SizedBox(height: 8),
            Text(
              dateTime != null
                  ? DateFormat('dd MMM yyyy, HH:mm').format(dateTime)
                  : 'Invalid date',
              style: const TextStyle(color: Colors.grey, fontSize: 14),
            ),
            if (relatedUserId != null)
              TextButton.icon(
                icon: const Icon(Icons.chat, size: 18),
                label: const Text("Chat"),
                onPressed: () => _startChatWithUser(relatedUserId),
              )
          ],
        ),
        trailing: IconButton(
          icon: const Icon(Icons.delete_outline, color: Colors.red),
          onPressed: () => _showDeleteConfirmation(notification),
        ),
      ),
    );
  }

  void _showDeleteConfirmation(Map<String, dynamic> notification) {
    showDialog(
      context: context,
      builder: (_) => AlertDialog(
        title: const Text('Delete Notification'),
        content: const Text('Are you sure you want to delete this notification?'),
        actions: [
          TextButton(onPressed: () => Navigator.pop(context), child: const Text('Cancel')),
          TextButton(
            onPressed: () {
              Navigator.pop(context);
              final id = notification['notificationId'] ?? notification['id'];
              if (id != null) _deleteNotification(id);
            },
            child: const Text('Delete', style: TextStyle(color: Colors.red)),
          ),
        ],
      ),
    );
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: const Text("Notifications"),
        backgroundColor:const Color.fromARGB(255, 89, 16, 74),
        foregroundColor: Colors.white,
        actions: [
          IconButton(
            icon: const Icon(Icons.refresh),
            onPressed: () async {
              await _checkForNewNotifications();
              await _loadNotifications();
            },
          ),
        ],
      ),
      body: isLoading
          ? const Center(child: CircularProgressIndicator())
          : userNotifications.isEmpty
              ? const Center(
                  child: Column(
                    mainAxisAlignment: MainAxisAlignment.center,
                    children: [
                      Icon(Icons.notifications_off, size: 80, color: Colors.grey),
                      SizedBox(height: 16),
                      Text("No notifications available",
                          style: TextStyle(fontSize: 18, color: Colors.grey)),
                    ],
                  ),
                )
              : RefreshIndicator(
                  onRefresh: _loadNotifications,
                  child: ListView.builder(
                    padding: const EdgeInsets.symmetric(vertical: 8),
                    itemCount: userNotifications.length,
                    itemBuilder: (_, index) =>
                        _buildNotificationCard(userNotifications[index]),
                  ),
                ),
    );
  }
}
