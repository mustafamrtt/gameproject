import socket
import json
import training
from training import train_model 
tcp_socket = socket.socket(socket.AF_INET,socket.SOCK_STREAM)

server_address = ('127.0.0.1',4343)

tcp_socket.setsockopt(socket.SOL_SOCKET,socket.SO_REUSEADDR,1)

tcp_socket.bind(server_address)

tcp_socket.listen(1)

messages = []

def buffer_parser(buffer):

    messages = []

    while b"\n" in buffer:
        
        
        line,buffer = buffer.split(b"\n",1)
        messages.append(line)

    return messages,buffer

while True:
    print("Waiting For Connection")
    connection, client = tcp_socket.accept()
    
    try:
        print("Connected to Client: {}".format(client))
        buffer = b""
        while True:
            data = connection.recv(1024)
            if not data:
                break
            buffer+=data    
            messages,buffer = buffer_parser(buffer)
            for msg in messages:
                msg  = msg.strip()
                if not msg:
                    continue
                
                response = train_model(msg)
                print(response)
                connection.sendall(response)

            print("Received Data: {}".format(data))
    except Exception as e:

        print(f"Error:{e}")
            
    finally:
        connection.close()

