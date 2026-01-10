// نفس الاستيرادات تماماً
import 'dart:io';
import 'package:flutter/material.dart';
import 'package:image_picker/image_picker.dart';
import 'package:intl/intl.dart';

import '../services/chat_service.dart';
import '../services/upload_service.dart';
import '../models/message_type.dart' as custom;

class ChatMessage {
  final String senderId;
  final String text;
  final String attachmentUrl;
  final custom.MessageType type;
  final DateTime timestamp;
  final bool isRead;
  final bool isDelivered;

  ChatMessage({
    required this.senderId,
    required this.text,
    required this.attachmentUrl,
    required this.type,
    required this.timestamp,
    required this.isRead,
    required this.isDelivered,
  });
}

class ChatScreen extends StatefulWidget {
  final String currentUserId;
  final String otherUserId;
  final String jwtToken;

  const ChatScreen({
    Key? key,
    required this.currentUserId,
    required this.otherUserId,
    required this.jwtToken,
  }) : super(key: key);

  @override
  State<ChatScreen> createState() => _ChatScreenState();
}

class _ChatScreenState extends State<ChatScreen> {
  final TextEditingController _messageController = TextEditingController();
  final List<ChatMessage> _messages = [];
  late ChatService _chatService;

  @override
  void initState() {
    super.initState();
    _chatService = ChatService(jwtToken: widget.jwtToken, userId: widget.currentUserId);
    _initChat().then((_) => _loadChatHistory());
  }

  Future<void> _initChat() async {
    await _chatService.connect(
      onMessageReceived: (
        String message,
        String fromUserId, {
        String? attachmentUrl,
        custom.MessageType? type,
        DateTime? timestamp,
        bool? isRead,
        bool? isDelivered,
      }) {
        setState(() {
          _messages.add(ChatMessage(
            senderId: fromUserId,
            text: message,
            attachmentUrl: attachmentUrl ?? '',
            type: type ?? custom.MessageType.text,
            timestamp: timestamp ?? DateTime.now(),
            isRead: isRead ?? false,
            isDelivered: isDelivered ?? false,
          ));
        });

        if (fromUserId == widget.otherUserId) {
          _chatService.markMessagesAsRead(fromUserId);
        }
      },
    );
  }

  void _loadChatHistory() async {
    final history = await _chatService.getChatHistory(widget.otherUserId);
    setState(() {
      _messages.clear();
      _messages.addAll(history.map((msg) => ChatMessage(
        senderId: msg['senderId'].toString(),
        text: msg['text'] ?? '',
        attachmentUrl: msg['attachmentUrl'] ?? '',
        type: _chatService.parseMessageType(msg['type']),
        timestamp: DateTime.tryParse(msg['timestamp'] ?? '') ?? DateTime.now(),
        isRead: msg['isRead'] ?? false,
        isDelivered: msg['isDelivered'] ?? false,
      )));
    });
    await _chatService.markMessagesAsRead(widget.otherUserId);
  }

  void _sendMessage() async {
    final text = _messageController.text.trim();
    if (text.isEmpty) return;

    await _chatService.sendMessage(
      toUserId: widget.otherUserId,
      message: text,
    );
    setState(() {
      _messages.add(ChatMessage(
        senderId: widget.currentUserId,
        text: text,
        attachmentUrl: '',
        type: custom.MessageType.text,
        timestamp: DateTime.now(),
        isRead: false,
        isDelivered: false,
      ));
    });
    _messageController.clear();
  }

  void _pickImage() async {
    final picked = await ImagePicker().pickImage(source: ImageSource.gallery);
    if (picked != null) {
      final url = await UploadService().uploadFile(File(picked.path), widget.jwtToken);
      if (url != null && url.isNotEmpty) {
        await _chatService.sendMessage(
          toUserId: widget.otherUserId,
          message: '',
          attachmentUrl: url,
          type: custom.MessageType.image,
        );
        setState(() {
          _messages.add(ChatMessage(
            senderId: widget.currentUserId,
            text: '',
            attachmentUrl: url,
            type: custom.MessageType.image,
            timestamp: DateTime.now(),
            isRead: false,
            isDelivered: false,
          ));
        });
      }
    }
  }

  Widget _buildMessageList() {
    return Padding(
      padding: const EdgeInsets.only(bottom: 16), // ✅ رفع الشات أكثر عن الحافة
      child: ListView.builder(
        reverse: true,
        itemCount: _messages.length,
        itemBuilder: (_, i) {
          final m = _messages[_messages.length - 1 - i];
          final isMe = m.senderId == widget.currentUserId;
          return _buildMessageBubble(m, isMe);
        },
      ),
    );
  }

  Widget _buildMessageBubble(ChatMessage message, bool isMe) {
   final timeString = DateFormat('hh:mm a').format(message.timestamp.toLocal());


    return Align(
      alignment: isMe ? Alignment.centerLeft : Alignment.centerRight,
      child: Container(
        margin: const EdgeInsets.symmetric(vertical: 6, horizontal: 12),
        padding: const EdgeInsets.all(12),
        decoration: BoxDecoration(
          color: isMe ? const Color.fromARGB(255, 117, 33, 130) : const Color.fromARGB(255, 143, 139, 139), // ✅ ألوان ثابتة
          borderRadius: BorderRadius.circular(14),
        ),
        child: Column(
          crossAxisAlignment: isMe ? CrossAxisAlignment.end : CrossAxisAlignment.start,
          children: [
           if (message.type == custom.MessageType.text)
  Text(
    message.text,
    style: const TextStyle(
      fontSize: 17, 
      color: Colors.white, 
    ),
  ),
            if (message.type == custom.MessageType.image)
              ClipRRect(
                borderRadius: BorderRadius.circular(8),
                child: Image.network(message.attachmentUrl, height: 150),
              ),
            const SizedBox(height: 6),
            Row(
              mainAxisSize: MainAxisSize.min,
              children: [
                Text(
                  timeString,
                  style: const TextStyle(color: Colors.white70, fontSize: 10),
                ),
                if (isMe)
                  Padding(
                    padding: const EdgeInsets.only(left: 4),
                    child: Icon(
                      message.isRead
                          ? Icons.done_all
                          : message.isDelivered
                              ? Icons.done_all
                              : Icons.done,
                      size: 14,
                      color: message.isRead
                          ? Colors.lightBlueAccent
                          : message.isDelivered
                              ? Colors.white54
                              : Colors.white54,
                    ),
                  ),
              ],
            ),
          ],
        ),
      ),
    );
  }

  @override
  void dispose() {
    _chatService.disconnect();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: const Text("Chat")),
      body: Column(
        children: [
          Expanded(child: _buildMessageList()),
          Padding(
            padding: const EdgeInsets.fromLTRB(8, 8, 8, 50), // ✅ زيادة البادينج السفلي
            child: Row(
              children: [
                IconButton(icon: const Icon(Icons.image), onPressed: _pickImage),
            Expanded(
  child: Container(
    decoration: BoxDecoration(
      color: Color(0xFFF3E5F5), // لون بنفسجي فاتح
      borderRadius: BorderRadius.circular(20),
    ),
    padding: const EdgeInsets.symmetric(horizontal: 12),
    child: TextField(
      controller: _messageController,
      decoration: const InputDecoration(
        border: InputBorder.none,
        hintText: "Type a message",
      ),
    ),
  ),
),

                IconButton(icon: const Icon(Icons.send), onPressed: _sendMessage),
              ],
            ),
          ),
        ],
      ),
    );
  }
}
