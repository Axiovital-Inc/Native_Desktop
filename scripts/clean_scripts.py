import sys

def clean_file(filename):
    with open(filename, 'rb') as f:
        data = f.read()

    # Strip any leading BOMs
    while data.startswith(b'\xef\xbb\xbf'):
        data = data[3:]

    text = data.decode('utf-8', errors='replace')

    # Fix PowerShell variable followed by colon
    text = text.replace('Windows $editionId:', 'Windows ${editionId}:')
    text = text.replace('$OperatorUser:', '${OperatorUser}:')

    # Replace unicode symbols
    replacements = {
        '═': '=', '─': '-', '│': '|', '┌': '+', '┐': '+', '└': '+', '┘': '+',
        '✓': '[PASS]', '✗': '[FAIL]', '•': '*', '→': '->', '○': 'o', '—': '--',
        '“': '"', '”': '"', '‘': "'", '’': "'"
    }
    for k, v in replacements.items():
        text = text.replace(k, v)

    # Write clean UTF-8 with a single BOM
    with open(filename, 'wb') as f:
        f.write(b'\xef\xbb\xbf' + text.encode('utf-8'))
    print(f'Cleaned {filename}')
import os

script_dir = os.path.dirname(os.path.abspath(__file__))
clean_file(os.path.join(script_dir, 'kiosk', 'enable_axiovital_kiosk.ps1'))
clean_file(os.path.join(script_dir, 'kiosk', 'disable_axiovital_kiosk.ps1'))
clean_file(os.path.join(script_dir, 'verification', 'verify_axiovital_kiosk.ps1'))
