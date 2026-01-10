import 'dart:convert';
import 'package:flutter/material.dart';
import 'package:http/http.dart' as http;
import 'chat_screen.dart';
import 'package:shared_preferences/shared_preferences.dart';
import 'package:testuser/config.dart';
import '../services/chat_service.dart';
import '../models/message_type.dart' ;


class ContactsScreen extends StatefulWidget {
  @override
  State<ContactsScreen> createState() => _ContactsScreenState();
}

class _ContactsScreenState extends State<ContactsScreen> {
  List<String> contacts = [];
  Map<String, int> unreadCounts = {};
  String? currentUserId;
  String? token;

  @override
  void initState() {
    super.initState();
    _loadData();
  }

  Future<void> _loadData() async {
    final prefs = await SharedPreferences.getInstance();
    token = prefs.getString('token');
    currentUserId = prefs.getString('userId');

    if (token == null || currentUserId == null) return;

    final response = await http.get(
      Uri.parse('${AppConfig.ip}:5000/api/chat/partners'),
      headers: {'Authorization': 'Bearer $token'},
    );

    if (response.statusCode == 200) {
      final ids = List<String>.from(json.decode(response.body));
      setState(() => contacts = ids);
      await _loadUnreadCounts();
    }
  }

  Future<void> _loadUnreadCounts() async {
    if (token == null || currentUserId == null) return;

    final chatService = ChatService(jwtToken: token!, userId: currentUserId!);

    // Optional: if you need WebSocket connection, connect here
await chatService.connect(
  onMessageReceived: (
    String message,
    String fromUserId, {
    String? attachmentUrl,
    MessageType? type,
    DateTime? timestamp,
    bool? isRead,
    bool? isDelivered,
  }) {
    // You can leave the body empty if you don’t need it here
  },
);

    try {
      final counts = await chatService.getUnreadCounts(currentUserId!);
      setState(() {
        unreadCounts = counts;
      });
    } catch (e) {
      print('Error fetching unread counts: $e');
    }

    await chatService.disconnect();
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: const Text('Chats')),
      body: ListView.builder(
        itemCount: contacts.length,
        itemBuilder: (_, i) {
          final id = contacts[i];
          final unread = unreadCounts[id] ?? 0;

          return ListTile(
            title: Text('User $id'),
            trailing: unread > 0
                ? CircleAvatar(
                    radius: 12,
                    backgroundColor: Colors.red,
                    child: Text(
                      unread.toString(),
                      style: const TextStyle(color: Colors.white, fontSize: 12),
                    ),
                  )
                : null,
            onTap: () {
              Navigator.push(
                context,
                MaterialPageRoute(
                  builder: (_) => ChatScreen(
                    currentUserId: currentUserId!,
                    otherUserId: id,
                    jwtToken: token!,
                  ),
                ),
              ).then((_) => _loadUnreadCounts()); // refresh on return
            },
          );
        },
      ),
    );
  }
}
