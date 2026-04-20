<template>
  <div class="report-preview-container">
    <el-card class="box-card">
      <template #header>
        <div class="clearfix">
          <span>{{ reportName }}</span>
          <div>
            <el-button type="primary" @click="handleQuery" :disabled="loading">查询</el-button>
            <el-button @click="resetAllParams">重置</el-button>
            <el-button type="success" @click="exportCurrentPage" :disabled="reportData.length === 0">导出当前页</el-button>
            <el-button type="primary" @click="exportAll" :loading="exportLoading">导出全部</el-button>
            <el-button @click="goBack">报表列表</el-button>
          </div>
        </div>
      </template>

      <!-- 查询条件区域：参数配置查询 + 字段配置查询 -->
      <div class="params-container" v-if="allQueryFields">
        <el-form :model="fieldQueryValues" label-width="100px">
          <el-row :gutter="20">
            <!-- 参数配置查询条件 -->
            <el-col :span="6" v-for="(param, index) in queryParamList" :key="'param-' + index">
              <el-form-item :label="param.displayName || param.name">
                <el-input v-model="paramValues[param.name]" v-if="param.controlType === 'input'" placeholder="请输入" />
                <el-select v-model="paramValues[param.name]" v-else-if="param.controlType === 'select'" placeholder="请选择" style="width: 100%" clearable filterable>
                  <template v-if="param.dictConfig">
                    <el-option
                      v-for="option in getDictOptions(param.dictConfig)"
                      :key="option.value"
                      :label="option.label"
                      :value="option.value"
                    />
                  </template>
                  <template v-else>
                    <el-option
                      v-for="option in parseFieldOptions(param.options)"
                      :key="option.value"
                      :label="option.label"
                      :value="option.value"
                    />
                  </template>
                </el-select>
                <el-date-picker
                  v-else-if="param.controlType === 'date'"
                  v-model="paramValues[param.name]"
                  type="date"
                  placeholder="选择日期"
                  style="width: 100%"
                  value-format="YYYY-MM-DD"
                />
                <el-date-picker
                  v-else-if="param.controlType === 'dateRange'"
                  v-model="paramValues[param.name]"
                  type="daterange"
                  range-separator="至"
                  start-placeholder="开始日期"
                  end-placeholder="结束日期"
                  style="width: 100%"
                  value-format="YYYY-MM-DD"
                  unlink-panels
                  :shortcuts="dateShortcuts"
                />
                <el-input-number v-else-if="param.controlType === 'number'" v-model="paramValues[param.name]" :controls="false" style="width: 100%" />
              </el-form-item>
            </el-col>
            <!-- 字段配置查询条件 -->
            <el-col :span="6" v-for="(field, index) in queryFields" :key="'field-' + index">
              <el-form-item :label="field.fieldText || field.fieldName">
                <el-input v-model="fieldQueryValues[field.fieldName]" v-if="field.type === 'input'" placeholder="请输入" />
                <el-select v-model="fieldQueryValues[field.fieldName]" v-else-if="field.type === 'select'" placeholder="请选择" style="width: 100%" clearable filterable>
                  <template v-if="field.dictConfig">
                    <el-option
                      v-for="option in getDictOptions(field.dictConfig)"
                      :key="option.value"
                      :label="option.label"
                      :value="option.value"
                    />
                  </template>
                  <template v-else>
                    <el-option
                      v-for="option in parseFieldOptions(field.options)"
                      :key="option.value"
                      :label="option.label"
                      :value="option.value"
                    />
                  </template>
                </el-select>
                <el-date-picker
                  v-else-if="field.type === 'date'"
                  v-model="fieldQueryValues[field.fieldName]"
                  type="date"
                  placeholder="选择日期"
                  style="width: 100%"
                  value-format="YYYY-MM-DD"
                />
                <el-date-picker
                  v-else-if="field.type === 'dateRange'"
                  v-model="fieldQueryValues[field.fieldName]"
                  type="daterange"
                  range-separator="至"
                  start-placeholder="开始日期"
                  end-placeholder="结束日期"
                  style="width: 100%"
                  value-format="YYYY-MM-DD"
                  unlink-panels
                  :shortcuts="dateShortcuts"
                />
                <div v-else-if="field.type === 'number'" style="display: flex; gap: 8px; width: 100%">
                  <el-select v-model="fieldQueryOperators[field.fieldName]" placeholder="操作符" style="width: 90px">
                    <el-option label="=" value="=" />
                    <el-option label=">" value=">" />
                    <el-option label=">=" value=">=" />
                    <el-option label="<" value="<" />
                    <el-option label="<=" value="<=" />
                  </el-select>
                  <el-input-number v-model="fieldQueryValues[field.fieldName]" :controls="false" style="flex: 1" />
                </div>
              </el-form-item>
            </el-col>
          </el-row>
        </el-form>
      </div>

      <!-- 报表结果区域 -->
      <div class="result-container">
        <el-table v-loading="loading" :data="tableData" style="width: 100%" border stripe :summary-method="getSummaries" show-summary @sort-change="handleSortChange">
          <el-table-column
            v-for="field in displayFields"
            :key="field.fieldName"
            :prop="field.fieldText || field.fieldName"
            :label="field.fieldText || field.fieldName"
            :width="field.width && field.width !== 'auto' ? field.width + 'px' : undefined"
            :min-width="field.width && field.width !== 'auto' ? undefined : 120"
            show-overflow-tooltip
            sortable="custom"
          >
            <template #default="{ row }">
              <span :class="{ 'total-cell': row._isSummary && field.total }">{{ getCellValue(row, field) }}</span>
            </template>
          </el-table-column>
        </el-table>

        <div class="pagination-container" v-if="total > 0">
          <el-pagination
            v-model:current-page="queryParams.page"
            v-model:page-size="queryParams.pageSize"
            :page-sizes="[10, 20, 50, 100]"
            layout="total, sizes, prev, pager, next, jumper"
            :total="total"
            @size-change="handleSizeChange"
            @current-change="handleCurrentChange"
          />
        </div>
      </div>
    </el-card>
  </div>
</template>

<script setup lang="ts">
import { ref, reactive, computed, onMounted } from 'vue';
import { ElMessage } from 'element-plus';
import { getAPI } from '/@/utils/axios-utils';
import { ReportApi } from '/@/api-services/apis/sys-report-api';
import { DataSourceApi } from '/@/api-services/apis/sys-data-source-api';
import { SysDictDataApi } from '/@/api-services/apis/sys-dict-data-api';
import { useRouter, useRoute } from 'vue-router';
import * as XLSX from 'xlsx-js-style';
import { service } from '/@/utils/request';
import { dayjs } from 'element-plus';

const router = useRouter();
const route = useRoute();

const reportId = ref(Number(route.query.id));
const reportName = ref('报表预览');
const loading = ref(false);
const exportLoading = ref(false);

const reportData = ref<any[]>([]);
const allReportData = ref<any[]>([]);
const total = ref(0);
const currentSql = ref('');
const dataSourceId = ref(0);

const queryParams = reactive({
  page: 1,
  pageSize: 10
});

const sortState = reactive({
  prop: '',
  order: ''
});

const fieldList = ref<any[]>([]);

const displayFields = computed(() => {
  return (fieldList.value || []).filter((field: any) => field && field.show !== false);
});

const queryFields = computed(() => {
  return (fieldList.value || []).filter((field: any) => field && field.query);
});

const paramList = ref<any[]>([]);

const queryParamList = computed(() => {
  return (paramList.value || []).filter((param: any) => param && param.isQueryCondition);
});

const allQueryFields = computed(() => {
  return queryParamList.value.length > 0 || queryFields.value.length > 0;
});

const paramValues = reactive<Record<string, any>>({});
const fieldQueryValues = reactive<Record<string, any>>({});
const fieldQueryOperators = reactive<Record<string, string>>({});

const dictOptionCache = reactive<Record<number, any[]>>({});

// 获取字典选项（响应式）
const getDictOptions = (dictConfigId: number) => {
  const id = Number(dictConfigId);
  if (!id) return [];
  // 访问 dictOptionCache 以建立响应式依赖
  void dictOptionCache[id];
  const options = dictOptionCache[id] || [];
  console.log('getDictOptions 被调用, id:', id, '缓存数据:', options);
  return options;
};

const dateShortcuts = [
  {
    text: '本周',
    value: () => {
      const start = dayjs().startOf('week').add(1, 'day').toDate();
      const end = dayjs().endOf('week').add(1, 'day').toDate();
      return [start, end];
    },
  },
  {
    text: '上周',
    value: () => {
      const start = dayjs().subtract(1, 'week').startOf('week').add(1, 'day').toDate();
      const end = dayjs().subtract(1, 'week').endOf('week').add(1, 'day').toDate();
      return [start, end];
    },
  },
  {
    text: '本月',
    value: () => {
      const start = dayjs().startOf('month').toDate();
      const end = dayjs().endOf('month').toDate();
      return [start, end];
    },
  },
  {
    text: '上月',
    value: () => {
      const start = dayjs().subtract(1, 'month').startOf('month').toDate();
      const end = dayjs().subtract(1, 'month').endOf('month').toDate();
      return [start, end];
    },
  },
  {
    text: '本季',
    value: () => {
      const start = dayjs().startOf('quarter').toDate();
      const end = dayjs().endOf('quarter').toDate();
      return [start, end];
    },
  },
  {
    text: '上季',
    value: () => {
      const start = dayjs().subtract(1, 'quarter').startOf('quarter').toDate();
      const end = dayjs().subtract(1, 'quarter').endOf('quarter').toDate();
      return [start, end];
    },
  },
  {
    text: '本年',
    value: () => {
      const start = dayjs().startOf('year').toDate();
      const end = dayjs().endOf('year').toDate();
      return [start, end];
    },
  },
  {
    text: '上年',
    value: () => {
      const start = dayjs().subtract(1, 'year').startOf('year').toDate();
      const end = dayjs().subtract(1, 'year').endOf('year').toDate();
      return [start, end];
    },
  },
];

const tableData = computed(() => {
  let data = [...reportData.value];
  
  // 应用排序
  if (sortState.prop && sortState.order) {
    const field = displayFields.value.find((f: any) => (f.fieldText || f.fieldName) === sortState.prop);
    if (field) {
      data.sort((a, b) => {
        let valA = getCellValue(a, field);
        let valB = getCellValue(b, field);
        
        // 转换为数字进行比较
        const numA = Number(valA);
        const numB = Number(valB);
        
        if (!isNaN(numA) && !isNaN(numB)) {
          return sortState.order === 'ascending' ? numA - numB : numB - numA;
        }
        
        // 字符串比较
        valA = String(valA);
        valB = String(valB);
        if (sortState.order === 'ascending') {
          return valA.localeCompare(valB, 'zh-CN');
        } else {
          return valB.localeCompare(valA, 'zh-CN');
        }
      });
    }
  }
  
  const start = (queryParams.page - 1) * queryParams.pageSize;
  const end = start + queryParams.pageSize;
  return data.slice(start, end);
});

const hasTotalFields = computed(() => {
  return displayFields.value.some((field: any) => field.total);
});

const parseFieldOptions = (optionsStr: string) => {
  if (!optionsStr) return [];
  return optionsStr.split(';').filter(Boolean).map((item: string) => {
    const parts = item.split(':');
    return { value: parts[0]?.trim(), label: parts[1]?.trim() || parts[0]?.trim() };
  });
};

const loadDictOptions = async (dictConfigId: number) => {
  const id = Number(dictConfigId);
  if (!id || dictOptionCache[id]) return;
  try {
    console.log('加载字典选项, dictConfigId:', id);
    const res = await getAPI(SysDictDataApi).apiSysDictDataListGet(id);
    if (res.data.code === 200) {
      const result = res.data.result || [];
      console.log('字典原始数据:', result);
      dictOptionCache[id] = result.filter((item: any) => item.status === 1).map((item: any) => ({
        value: item.value,
        label: item.label
      }));
      console.log('字典选项处理后:', dictOptionCache[id]);
    } else {
      console.error('字典接口返回错误码:', res.data.code, res.data.message);
    }
  } catch (e) {
    console.error('加载字典选项失败:', e);
  }
};

const loadReportDetail = async () => {
  if (!reportId.value) {
    ElMessage.error('报表ID不存在');
    goBack();
    return;
  }

  loading.value = true;
  try {
    const res = await getAPI(ReportApi).apiSysReportDetailGet(undefined, { params: { id: reportId.value } });
    if (res.data.code === 200 && res.data.result) {
      const report = res.data.result;
      reportName.value = report.name || '报表预览';
      currentSql.value = report.sql || '';
      dataSourceId.value = report.dataSourceId || 0;

      if (report.fieldConfig) {
        try {
          fieldList.value = JSON.parse(report.fieldConfig);
          fieldList.value.forEach((field: any) => {
            if (field && field.show === undefined) field.show = true;
            if (field && field.query === undefined) field.query = false;
            if (field && field.total === undefined) field.total = false;
          });

          const dictLoadPromises: Promise<void>[] = [];
          console.log('开始加载字段字典，queryFields:', queryFields.value);
          console.log('fieldConfig 原始数据:', report.fieldConfig);
          queryFields.value.forEach((field: any) => {
            console.log('检查字段:', field.fieldName, 'type:', field.type, 'type类型:', typeof field.type, 'dictConfig:', field.dictConfig, 'dictConfig类型:', typeof field.dictConfig);
            if (field.type === 'select') {
              if (field.dictConfig) {
                console.log('添加字典加载任务, dictConfig:', field.dictConfig);
                dictLoadPromises.push(loadDictOptions(field.dictConfig));
              }
            }
          });

          // 等待所有字典选项加载完成
          if (dictLoadPromises.length > 0) {
            await Promise.all(dictLoadPromises);
          }
        } catch (e) {
          console.error('解析字段配置失败:', e);
          fieldList.value = [];
        }
      }

      if (report.paramConfig) {
        try {
          paramList.value = JSON.parse(report.paramConfig);
          paramList.value.forEach((param: any) => {
            if (param && param.name) {
              if (param.controlType === 'dateRange') {
                paramValues[param.name] = [];
              } else {
                paramValues[param.name] = '';
              }
            }
          });

          // 加载参数字典选项
          const paramDictPromises: Promise<void>[] = [];
          queryParamList.value.forEach((param: any) => {
            if (param.controlType === 'select') {
              if (param.dictConfig) {
                paramDictPromises.push(loadDictOptions(param.dictConfig));
              }
            }
          });
          if (paramDictPromises.length > 0) {
            await Promise.all(paramDictPromises);
          }
        } catch (e) {
          console.error('解析参数配置失败:', e);
          paramList.value = [];
        }
      }

      queryFields.value.forEach((field: any) => {
        if (field.type === 'dateRange') {
          fieldQueryValues[field.fieldName] = [];
        } else if (field.type === 'number') {
          fieldQueryValues[field.fieldName] = undefined;
          fieldQueryOperators[field.fieldName] = '=';
        } else {
          fieldQueryValues[field.fieldName] = '';
        }
      });
    } else {
      ElMessage.error(res.data.message || '获取报表详情失败');
      goBack();
    }
  } catch (error: any) {
    console.error('获取报表详情失败:', error);
    ElMessage.error('获取报表详情失败');
    goBack();
  } finally {
    loading.value = false;
  }
};

const getCellValue = (row: any, field: any) => {
  if (row._isSummary) {
    if (field.total) {
      const key = field.fieldText && field.fieldText.trim() !== '' ? field.fieldText : field.fieldName;
      const val = row[key];
      return typeof val === 'number' ? val.toFixed(2) : val;
    }
    const key = field.fieldText && field.fieldText.trim() !== '' ? field.fieldText : field.fieldName;
    return row[key] || '';
  }
  
  // 优先级1: 直接使用 fieldText（列别名）
  if (field.fieldText && field.fieldText.trim() !== '' && row[field.fieldText] !== undefined) {
    return row[field.fieldText];
  }
  
  // 优先级2: 使用 fieldName
  if (row[field.fieldName] !== undefined) {
    return row[field.fieldName];
  }
  
  // 优先级3: 忽略大小写精确匹配
  for (const rowKey of Object.keys(row)) {
    if (rowKey.toLowerCase() === field.fieldName.toLowerCase()) {
      return row[rowKey];
    }
  }
  
  // 优先级4: 忽略大小写匹配 fieldText
  if (field.fieldText && field.fieldText.trim() !== '') {
    for (const rowKey of Object.keys(row)) {
      if (rowKey.toLowerCase() === field.fieldText.toLowerCase()) {
        return row[rowKey];
      }
    }
  }
  
  // 优先级5: 包含匹配（字段名包含在rowKey中或rowKey包含在字段名中）
  for (const rowKey of Object.keys(row)) {
    const rowKeyLower = rowKey.toLowerCase();
    const fieldNameLower = field.fieldName.toLowerCase();
    const fieldTextLower = field.fieldText ? field.fieldText.toLowerCase() : '';
    
    if (rowKeyLower.includes(fieldNameLower) || fieldNameLower.includes(rowKeyLower)) {
      return row[rowKey];
    }
    if (fieldTextLower && (rowKeyLower.includes(fieldTextLower) || fieldTextLower.includes(rowKeyLower))) {
      return row[rowKey];
    }
  }
  
  return '';
};

const getSummaries = (param: any) => {
  const { columns } = param;
  const sums: string[] = [];
  columns.forEach((column: any, index: number) => {
    if (index === 0) {
      sums[index] = '合计';
      return;
    }
    const field = displayFields.value.find((f: any) => (f.fieldText || f.fieldName) === column.label);
    if (field && field.total) {
      const values = allReportData.value.map((item: any) => {
        // 优先使用 fieldText（列别名）作为键名，因为子查询结果使用别名
        const key = (field.fieldText && field.fieldText.trim() !== '') ? field.fieldText : field.fieldName;
        const val = item[key];
        const num = Number(val);
        return isNaN(num) ? 0 : num;
      });
      const sum = values.reduce((prev: number, curr: number) => prev + curr, 0);
      sums[index] = sum.toFixed(2);
    } else {
      sums[index] = '';
    }
  });
  return sums;
};

// 替换SQL中的@参数占位符
const replaceSqlParams = (baseSql: string): string => {
  let sql = baseSql;
  const processedParams: Record<string, any> = {};
  const paramConfig = paramList.value || [];

  // 提取SQL中所有@参数
  const sqlParams: string[] = [];
  const paramRegex = /@[\w\u4e00-\u9fa5]+/g;
  let match;
  while ((match = paramRegex.exec(sql)) !== null) {
    const param = match[0];
    if (!sqlParams.includes(param)) sqlParams.push(param);
  }

  // 处理参数值
  paramConfig.forEach((param: any) => {
    if (!param || !param.name) return;
    const value = paramValues[param.name];

    if (param.controlType === 'dateRange') {
      const formatDate = (d: any) => {
        if (!d) return null;
        try {
          const date = new Date(d);
          if (isNaN(date.getTime())) return null;
          return date.getFullYear() + '-' + String(date.getMonth() + 1).padStart(2, '0') + '-' + String(date.getDate()).padStart(2, '0');
        } catch (e) {
          return null;
        }
      };
      let startDate: string | null = null;
      let endDate: string | null = null;
      if (Array.isArray(value) && value.length === 2 && value[0] && value[1]) {
        startDate = formatDate(value[0]);
        endDate = formatDate(value[1]);
      } else {
        startDate = '0001-01-01';
        endDate = '9999-12-31';
      }

      if (startDate && endDate) {
        processedParams[param.name] = startDate;
        if (param.endParam) {
          processedParams[param.endParam] = endDate;
        } else {
          // 自动匹配结束参数
          const paramName = param.name;
          for (const sqlParam of sqlParams) {
            const cleanSqlParam = sqlParam.replace(/^@/, '');
            if (cleanSqlParam !== paramName && !processedParams[cleanSqlParam] && !processedParams[sqlParam] && !processedParams[sqlParam.replace(/^@/, '')]) {
              const isDateRelated = (p: string) => p.includes('rq') || p.includes('date') || p.includes('time');
              if (isDateRelated(paramName) && isDateRelated(cleanSqlParam)) {
                processedParams[cleanSqlParam] = endDate;
                break;
              }
            }
          }
        }
      }
    } else if (param.controlType === 'date') {
      if (value) {
        try {
          const date = new Date(value);
          if (!isNaN(date.getTime())) {
            processedParams[param.name] = date.getFullYear() + '-' + String(date.getMonth() + 1).padStart(2, '0') + '-' + String(date.getDate()).padStart(2, '0');
          }
        } catch (e) {
          // ignore
        }
      }
    } else if (value !== undefined && value !== null && value !== '') {
      processedParams[param.name] = value;
    }
  });

  // 替换SQL中的参数占位符
  for (const [key, val] of Object.entries(processedParams)) {
    const cleanKey = key.replace(/^@/, '');
    const isDateType = typeof val === 'string' && /^\d{4}-\d{2}-\d{2}$/.test(val);
    if (isDateType) {
      sql = sql.replace(new RegExp('@' + cleanKey, 'g'), String(val));
    } else {
      sql = sql.replace(new RegExp('@' + cleanKey, 'g'), "'" + val + "'");
    }
  }

  return sql;
};

// 将参数替换后的SQL作为子查询，在外层追加字段查询条件
const wrapSqlWithFieldQuery = (paramReplacedSql: string): string => {
  const conditions: string[] = [];

  queryFields.value.forEach((field: any) => {
    const value = fieldQueryValues[field.fieldName];

    // 空值不加入查询条件
    if (value === undefined || value === null || value === '') return;

    // 使用 fieldText（列别名）作为外层查询的列名
    const colName = field.fieldText && field.fieldText.trim() !== '' ? field.fieldText : field.fieldName;
    // Oracle 中引用列名（含中文时需加双引号）
    const quotedColName = /[\u4e00-\u9fa5]/.test(colName) ? `"${colName}"` : colName;

    if (field.type === 'dateRange') {
      if (Array.isArray(value) && value.length === 2 && value[0] && value[1]) {
        conditions.push(`b.${quotedColName} >= '${value[0]}' AND b.${quotedColName} <= '${value[1]}'`);
      }
    } else if (field.type === 'date') {
      conditions.push(`b.${quotedColName} = '${value}'`);
    } else if (field.type === 'select') {
      conditions.push(`b.${quotedColName} = '${value}'`);
    } else if (field.type === 'number') {
      // 数字类型使用选择的操作符
      if (isNaN(Number(value))) return;
      const operator = fieldQueryOperators[field.fieldName] || '=';
      conditions.push(`b.${quotedColName} ${operator} ${value}`);
    } else {
      conditions.push(`b.${quotedColName} like '%${value}%'`);
    }
  });

  if (conditions.length === 0) {
    return paramReplacedSql;
  }

  const whereClause = conditions.join(' AND ');
  // 去除原始SQL末尾的分号（如果有）
  const cleanSql = paramReplacedSql.replace(/;\s*$/, '').trim();
  // 将原始SQL作为子查询（Oracle 表别名不使用 AS 关键字）
  return `SELECT * FROM (${cleanSql}) b WHERE ${whereClause}`;
};

const handleQuery = async () => {
  if (!currentSql.value) {
    ElMessage.warning('报表SQL为空');
    return;
  }

  loading.value = true;
  try {
    if (!dataSourceId.value) {
      ElMessage.error('报表数据源未配置');
      return;
    }

    // 第一步：替换SQL中的@参数占位符
    let sql = replaceSqlParams(currentSql.value);
    console.log('参数替换后SQL:', sql);

    // 第二步：将SQL作为子查询，在外层追加字段查询条件
    sql = wrapSqlWithFieldQuery(sql);
    console.log('最终SQL:', sql);

    const queryRes = await service.post('/api/sysDataSource/executeSql', { sql, dataSourceId: dataSourceId.value });

    if (queryRes.data.code === 200 && queryRes.data.result) {
      allReportData.value = queryRes.data.result;
      reportData.value = [...allReportData.value];
      total.value = reportData.value.length;
    } else {
      ElMessage.error(queryRes.data.message || '执行SQL失败');
      reportData.value = [];
      allReportData.value = [];
      total.value = 0;
    }
  } catch (error: any) {
    console.error('执行报表查询失败:', error);
    ElMessage.error('执行报表查询失败: ' + (error.message || ''));
    reportData.value = [];
    allReportData.value = [];
    total.value = 0;
  } finally {
    loading.value = false;
  }
};

const handleSizeChange = (size: number) => {
  queryParams.pageSize = size;
  queryParams.page = 1;
};

const handleCurrentChange = (current: number) => {
  queryParams.page = current;
};

const handleSortChange = ({ prop, order }: any) => {
  console.log('排序变化:', { prop, order });
  sortState.prop = prop;
  sortState.order = order;
  // 排序时重置到第一页
  queryParams.page = 1;
};

const resetFieldParams = () => {
  queryFields.value.forEach((field: any) => {
    if (field.type === 'dateRange') {
      fieldQueryValues[field.fieldName] = [];
    } else if (field.type === 'number') {
      fieldQueryValues[field.fieldName] = undefined;
      fieldQueryOperators[field.fieldName] = '=';
    } else {
      fieldQueryValues[field.fieldName] = '';
    }
  });
};

const resetParams = () => {
  (paramList.value || []).forEach((param: any) => {
    if (!param || !param.name) return;
    if (param.controlType === 'dateRange') {
      paramValues[param.name] = [];
    } else {
      paramValues[param.name] = '';
    }
  });
};

const resetAllParams = () => {
  resetParams();
  resetFieldParams();
};

const getCurrentPageData = () => {
  const start = (queryParams.page - 1) * queryParams.pageSize;
  const end = start + queryParams.pageSize;
  return reportData.value.slice(start, end);
};

const exportCurrentPage = () => {
  const data = getCurrentPageData();
  if (data.length === 0) {
    ElMessage.warning('暂无数据可导出');
    return;
  }
  try {
    const fields = displayFields.value;
    const headers = fields.map((field: any) => field.fieldText || field.fieldName);
    const rows = data.map((row: any) => fields.map((field: any) => row[field.fieldName] ?? ''));
    const ws = XLSX.utils.aoa_to_sheet([headers, ...rows]);
    const wb = XLSX.utils.book_new();
    XLSX.utils.book_append_sheet(wb, ws, reportName.value);
    XLSX.writeFile(wb, `${reportName.value}_${new Date().getTime()}.xlsx`);
    ElMessage.success('导出成功');
  } catch (error: any) {
    console.error('导出失败:', error);
    ElMessage.error('导出失败');
  }
};

const exportAll = async () => {
  if (allReportData.value.length === 0) {
    ElMessage.warning('暂无数据可导出');
    return;
  }
  exportLoading.value = true;
  try {
    const fields = displayFields.value;
    const headers = fields.map((field: any) => field.fieldText || field.fieldName);
    const rows = allReportData.value.map((row: any) => fields.map((field: any) => row[field.fieldName] ?? ''));
    const ws = XLSX.utils.aoa_to_sheet([headers, ...rows]);
    const wb = XLSX.utils.book_new();
    XLSX.utils.book_append_sheet(wb, ws, reportName.value);
    XLSX.writeFile(wb, `${reportName.value}_全部_${new Date().getTime()}.xlsx`);
    ElMessage.success(`导出成功，共 ${allReportData.value.length} 条数据`);
  } catch (error: any) {
    console.error('导出全部失败:', error);
    ElMessage.error('导出全部失败');
  } finally {
    exportLoading.value = false;
  }
};

const goBack = () => {
  router.push('/report/design');
};

onMounted(() => {
  loadReportDetail();
});
</script>

<style scoped>
.report-preview-container {
  padding: 5px;
}

.box-card {
  margin-bottom: 20px;
}

.clearfix {
  display: flex;
  justify-content: space-between;
  align-items: center;
}

.params-container {
  margin-bottom: 10px;
  padding: 5px 5px 5px 5px;
  border: 1px solid #e4e7ed;
  border-radius: 4px;
  background-color: #fafafa;
}

.params-container :deep(.el-form-item) {
  margin-bottom: 5px !important;
}

.params-container :deep(.el-row:last-child) {
  margin-bottom: 0;
}

.result-container {
  margin-top: 20px;
}

.pagination-container {
  margin-top: 20px;
  display: flex;
  justify-content: flex-end;
}

.total-cell {
  font-weight: bold;
  color: #f56c6c;
}

/* 表格列名加粗 */
:deep(.el-table__header .cell) {
  font-weight: bold !important;
  text-align: center !important;
}

/* 合计行样式 */
:deep(.el-table__footer-wrapper .el-table__row) {
  background-color: #fef0f0 !important;
}

:deep(.el-table__footer-wrapper tbody td) {
  background-color: #fef0f0 !important;
  font-weight: bold !important;
  color: #e6a23c !important;
}

:deep(.el-table__footer-wrapper .cell) {
  font-weight: bold !important;
  color: #e6a23c !important;
}
</style>
