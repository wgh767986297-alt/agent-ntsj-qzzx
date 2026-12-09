#巡查记录汇总

本周有 **3 条待处理记录**，请优先核对 `SAT-01`。

##处理清单

-**现场照片**：补齐两处点位的附件。
-**处理结果**：确认一处回访结论。

###文字与链接

这里有 *斜体说明*、~~已撤销事项~~ 和 [示例链接](https://example.com)。

1. 核对现场记录
2. 补齐归档信息
   - 核对编号
   - 记录处理时间

| 点位 | 状态 | 负责人 |
| --- | --- | --- |
| 东区 | 待补照片 | 值班一组 |
| 西区 | 待复查 | 值班二组 |

> 备注：表格较宽时可横向滚动查看。

---

```rust
use tokio::net::TcpStream;
pub struct RecordSummary {
    pub pending: usize,
    pub reviewed: usize,
}
```

```java
public class RecordSummary {
    public int pending = 3;
}
```

```python
def pending_count():
    return 3
```

```json
{ "pending": 3 }
```

```
plain text without a language label
```
