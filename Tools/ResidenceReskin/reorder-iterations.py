# ITERATIONS.md 节排序修正：把 HIGH-ACCOUNT-EVAL-20261126 移到 FIVE-SYS-RESKIN-20261125 之后。
import io, sys
sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding='utf-8', errors='replace')
p = 'Design/ITERATIONS.md'
text = open(p, encoding='utf-8').read()
H_NEW = '## HIGH-ACCOUNT-EVAL-20261126'
H_OLD = '## FIVE-SYS-RESKIN-20261125'
i_new = text.index(H_NEW)
i_old = text.index(H_OLD)
assert i_new < i_old, '顺序与预期不符，请人工检查'
head = text[:i_new]
new_block = text[i_new:i_old].rstrip() + '\n'
old_block = text[i_old:].rstrip() + '\n'
open(p, 'w', encoding='utf-8').write(head + old_block + '\n' + new_block)
print('reordered ok')
