import socket
import argparse


tcp_socket = socket.socket(socket.AF_INET,socket.SOCK_STREAM)

server_address = ('127.0.0.1',7000)

tcp_socket.setsockopt(socket.SOL_SOCKET,socket.SO_REUSEADDR,1)

tcp_socket.bind(server_address)

tcp_socket.listen(1)




parser = argparse.ArgumentParser()
parser.add_argument("--mode", choices=["train", "test"], default="train")
parser.add_argument("--model", choices=["trained","untrained"], default = "untrained")
args = parser.parse_args()


    

def buffer_parser(buffer):
    messages = []
    

    while b"\n" in buffer:
        
        
        line,buffer = buffer.split(b"\n",1)
        messages.append(line)

    return messages,buffer

if args.mode == "test":
    from inference import select_model,predict_action
    select_model(args.model)
else:
    from training import train_model,select_model
    select_model(args.model)

print("SERVER_READY", flush = True)

while True:
    
    print("Waiting For Connection")
    connection, client = tcp_socket.accept()
    
    try:
        connection.setsockopt(socket.IPPROTO_TCP, socket.TCP_NODELAY, 1)
        print("Connected to Client: {}".format(client), flush=True)
        buffer = b""
        while True:
            data = connection.recv(65536)
            if not data:
                break
            buffer += data
            messages, buffer = buffer_parser(buffer)
            for msg in messages:
                msg = msg.strip()
                if not msg:
                    continue
                if args.mode == "test":
                    response = predict_action(msg)
                    if response:
                        connection.sendall(response)
                elif args.mode == "train":
                    response = train_model(msg)
                    if response:
                        connection.sendall(response)
    except Exception as e:

        print(f"Error:{e}")
            
    finally:
        connection.close()

