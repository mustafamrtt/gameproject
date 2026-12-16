import argparse
import json
import socket
import sys
import traceback


def buffer_parser(buffer: bytes):
    messages = []
    while b"\n" in buffer:
        line, buffer = buffer.split(b"\n", 1)
        messages.append(line)
    return messages, buffer


def format_response(response) -> bytes | None:
    if response is None:
        return None
    if isinstance(response, dict):
        response = json.dumps(response)
    if isinstance(response, str):
        response = response.encode("utf-8")
    if not response:
        return None
    if not response.endswith(b"\n"):
        response += b"\n"
    return response


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--host", default="127.0.0.1")
    parser.add_argument("--port", type=int, default=7000)
    parser.add_argument("--mode", choices=["train", "test"], default="train")
    parser.add_argument("--model", choices=["trained", "untrained"], default="untrained")
    args, _ = parser.parse_known_args()

    try:
        if args.mode == "test":
            from inference import predict_action, select_model

            select_model(args.model)
        else:
            from training import select_model, train_model

            select_model(args.model)
    except Exception:
        print("[FATAL] Model yuklenirken exception olustu:", file=sys.stderr, flush=True)
        traceback.print_exc()
        sys.exit(1)

    tcp_socket = socket.socket(socket.AF_INET, socket.SOCK_STREAM)
    tcp_socket.setsockopt(socket.SOL_SOCKET, socket.SO_REUSEADDR, 1)

    try:
        tcp_socket.bind((args.host, args.port))
        tcp_socket.listen(1)
        tcp_socket.settimeout(1.0)
    except Exception:
        print(f"[FATAL] Soket baslatilamadi ({args.host}:{args.port}):", file=sys.stderr, flush=True)
        traceback.print_exc()
        tcp_socket.close()
        sys.exit(1)

    print("SERVER_READY", flush=True)

    try:
        while True:
            print("Waiting For Connection", flush=True)
            connection = None
            client = None

            while connection is None:
                try:
                    connection, client = tcp_socket.accept()
                except TimeoutError:
                    continue

            try:
                connection.settimeout(1.0)
                connection.setsockopt(socket.IPPROTO_TCP, socket.TCP_NODELAY, 1)
                print(f"Connected to Client: {client}", flush=True)
                buffer = b""

                while True:
                    try:
                        data = connection.recv(65536)
                    except TimeoutError:
                        continue

                    if not data:
                        print(f"Client baglantiyi kapatti: {client}", flush=True)
                        break

                    buffer += data
                    messages, buffer = buffer_parser(buffer)

                    for msg in messages:
                        msg = msg.strip()
                        if not msg:
                            continue

                        try:
                            raw_response = (
                                predict_action(msg)
                                if args.mode == "test"
                                else train_model(msg)
                            )
                        except Exception:
                            print(f"[ERROR] Mesaj islenirken exception olustu | Ham veri: {msg!r}", file=sys.stderr, flush=True)
                            traceback.print_exc()
                            raise

                        payload = format_response(raw_response)
                        if not payload:
                            print(f"[WARNING] Model bos (None) yanit dondurdu | Mesaj: {msg!r}", file=sys.stderr, flush=True)
                            continue

                        connection.sendall(payload)
            except KeyboardInterrupt:
                raise
            except Exception:
                print(f"[ERROR] Client oturumunda exception ({client}):", file=sys.stderr, flush=True)
                traceback.print_exc()
            finally:
                connection.close()
                print("Client Disconnected", flush=True)
    except KeyboardInterrupt:
        print("\nServer kapatiliyor...", flush=True)
    finally:
        tcp_socket.close()


if __name__ == "__main__":
    main()